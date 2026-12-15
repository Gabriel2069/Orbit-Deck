using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PhoneBox.Agent;

/// <summary>
/// macOS: a menu bar icon (phone symbol and a menu: status, settings, updates, restart, log, start at login, quit) while the agent runs as PhoneBox.app. It talks to AppKit
/// through the Objective-C runtime from the agent's own process, so there is still one binary with one code signature
/// (the Accessibility permission belongs to that identity, see sign-macos-agent). AppKit needs the process's main thread:
/// Program runs the web host on a worker thread and gives the main thread to <see cref="Run"/>.
/// It is on only inside PhoneBox.app (or with --menu-bar): the agent started by setup.sh / launchd or over SSH has no
/// menu bar, and AppKit aborts the process without a login session, which is checked first.
/// </summary>
internal static class MacMenuBar
{
    /// <summary>Inside PhoneBox.app, or asked for with --menu-bar; --no-menu-bar and PHONEBOX_NO_MENU_BAR turn it off.</summary>
    internal static bool Wanted(string[] args, bool inBundle, Func<string, string?> env) =>
        OperatingSystem.IsMacOS()
        && !args.Contains("--no-menu-bar")
        && string.IsNullOrEmpty(env("PHONEBOX_NO_MENU_BAR"))
        && (inBundle || args.Contains("--menu-bar"));

    private const string Lib = "/usr/lib/libobjc.A.dylib";
    [DllImport(Lib)] private static extern IntPtr objc_getClass(string name);
    [DllImport(Lib)] private static extern IntPtr sel_registerName(string name);
    [DllImport(Lib)] private static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, nint extraBytes);
    [DllImport(Lib)] private static extern void objc_registerClassPair(IntPtr cls);
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.I1)] private static extern bool class_addMethod(IntPtr cls, IntPtr sel, IntPtr imp, string types);
    [DllImport(Lib)] private static extern IntPtr objc_autoreleasePoolPush();
    [DllImport(Lib)] private static extern void objc_autoreleasePoolPop(IntPtr pool);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel, double a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a, IntPtr b);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a, IntPtr b, IntPtr c);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr SendMainThread(IntPtr self, IntPtr sel, IntPtr a, IntPtr b, sbyte wait, IntPtr modes);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr SendEvent(IntPtr self, IntPtr sel, ulong mask, IntPtr date, IntPtr mode, sbyte dequeue);
    [DllImport("/usr/lib/libSystem.B.dylib")] private static extern int pthread_main_np();
    [DllImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices")] private static extern IntPtr CGSessionCopyCurrentDictionary();
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")] private static extern void CFRelease(IntPtr cf);

    private delegate void Action3(IntPtr self, IntPtr sel, IntPtr sender);
    private delegate nuint Terminate(IntPtr self, IntPtr sel, IntPtr sender);
    private delegate sbyte Reopen(IntPtr self, IntPtr sel, IntPtr sender, sbyte visibleWindows);
    // kept in fields: the Objective-C runtime holds only the raw function pointers
    private static Action3? _clicked;
    private static Terminate? _shouldTerminate;
    private static Reopen? _shouldReopen;
    private static volatile bool _quitting;
    private static ILogger? _log;
    private static IntPtr _app, _menu, _handler;
    private static Action3? _closeMenuOnMain;
    private static readonly System.Collections.Concurrent.ConcurrentQueue<Action> MainActions = new();
    private static bool _modalOpen;

    private static IntPtr Cls(string name) => objc_getClass(name);
    private static IntPtr Sel(string name) => sel_registerName(name);
    private static IntPtr Str(string text)
    {
        var utf8 = Marshal.StringToCoTaskMemUTF8(text);
        try { return Send(Cls("NSString"), Sel("stringWithUTF8String:"), utf8); }
        finally { Marshal.FreeCoTaskMem(utf8); }
    }

    /// <summary>True when this process may use AppKit: on the main thread, in a logged-in GUI session.</summary>
    internal static bool CanRun()
    {
        if (pthread_main_np() == 0) return false;
        var session = CGSessionCopyCurrentDictionary(); // null without a login session (SSH, a daemon): AppKit would abort
        if (session == IntPtr.Zero) return false;
        CFRelease(session);
        return true;
    }

    /// <summary>One line of the menu. Dynamic parts are re-read about once a second while the menu is closed.</summary>
    internal sealed record MenuEntry(string Title, Action? Click = null, Func<string>? DynamicTitle = null, Func<bool>? Visible = null,
        Func<bool>? Checked = null, Func<bool>? Enabled = null, string Key = "")
    {
        public static readonly MenuEntry Separator = new("-");
        public bool IsSeparator => Title == "-";
    }

    private static MenuEntry[] _entries = [];

    /// <summary>
    /// Shows the icon and runs the main thread's event loop until <paramref name="hostStopped"/> says the agent is
    /// shutting down. A click runs the entry's action on a worker thread, so a slow one never freezes the menu bar.
    /// </summary>
    internal static void Run(MenuEntry[] entries, Func<bool> hostStopped, CancellationToken stopping, Action stop, Action openSettings, ILogger log)
    {
        _entries = entries;
        _log = log;
        NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit");
        var app = _app = Send(Cls("NSApplication"), Sel("sharedApplication"));
        Send(app, Sel("setActivationPolicy:"), (IntPtr)1); // accessory: no Dock icon, no menu bar of its own

        _clicked = (_, _, sender) =>
        {
            var index = (int)Send(sender, Sel("tag"));
            if (index < 0 || index >= _entries.Length || _entries[index].Click is not { } click) return;
            _ = Task.Run(() => Guard(click));
        };
        var target = Cls("PhoneBoxMenuTarget");
        if (target == IntPtr.Zero)
        {
            var created = objc_allocateClassPair(Cls("NSObject"), "PhoneBoxMenuTarget", 0);
            class_addMethod(created, Sel("menuClicked:"), Marshal.GetFunctionPointerForDelegate(_clicked), "v@:@");
            _closeMenuOnMain = (_, _, _) => { Send(_menu, Sel("cancelTracking")); if (_modalOpen) Send(_app, Sel("abortModal")); };
            class_addMethod(created, Sel("closeMenu:"), Marshal.GetFunctionPointerForDelegate(_closeMenuOnMain), "v@:@");
            objc_registerClassPair(created);
            target = created;
        }
        var handler = _handler = Send(Send(target, Sel("alloc")), Sel("init"));

        // Every way of quitting the app goes through the host's own shutdown. Without a delegate AppKit answers a quit from
        // the system (logout, shutdown, `osascript -e 'quit app id ...'`) with -[NSApp terminate:], which calls exit() on this
        // thread at once: the hosted services never stop. So the host is stopped first and waited for (this thread has
        // nothing else to do, and no service needs it); then AppKit may end the process (NSTerminateNow), also when the host
        // has not stopped within 10 s: cancelling would cancel the user's logout or shutdown, which is worse. Only a restart
        // that is under way (it must run Program's tail) is answered with NSTerminateCancel: the loop below ends when the
        // host does, and the process leaves through Program.
        // (NSTerminateLater would be the usual answer for "not yet", but it parks this thread in a loop of AppKit's own.)
        _shouldTerminate = (_, _, _) =>
        {
            Guard(stop);
            var limit = DateTime.UtcNow.AddSeconds(10);
            while (!hostStopped() && DateTime.UtcNow < limit) Thread.Sleep(50);
            return AppRestart.Requested ? 0u : 1u;
        };
        // a second double-click on the running app asks it to "reopen"; with no window it opens the settings instead
        _shouldReopen = (_, _, _, _) => { _ = Task.Run(() => Guard(openSettings)); return 0; };
        var delegateClass = Cls("PhoneBoxAppDelegate");
        if (delegateClass == IntPtr.Zero)
        {
            delegateClass = objc_allocateClassPair(Cls("NSObject"), "PhoneBoxAppDelegate", 0);
            class_addMethod(delegateClass, Sel("applicationShouldTerminate:"), Marshal.GetFunctionPointerForDelegate(_shouldTerminate), "Q@:@");
            class_addMethod(delegateClass, Sel("applicationShouldHandleReopen:hasVisibleWindows:"), Marshal.GetFunctionPointerForDelegate(_shouldReopen), "c@:@c");
            objc_registerClassPair(delegateClass);
        }
        Send(app, Sel("setDelegate:"), Send(Send(delegateClass, Sel("alloc")), Sel("init"))); // the app keeps only a weak reference, so it is never released here

        var menu = _menu = Send(Send(Cls("NSMenu"), Sel("alloc")), Sel("init"));
        Send(menu, Sel("setAutoenablesItems:"), IntPtr.Zero); // we set enabled ourselves
        var items = new IntPtr[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.IsSeparator) items[i] = Send(Cls("NSMenuItem"), Sel("separatorItem"));
            else
            {
                items[i] = Send(Send(Cls("NSMenuItem"), Sel("alloc")), Sel("initWithTitle:action:keyEquivalent:"),
                    Str(entry.Title), entry.Click is null ? IntPtr.Zero : Sel("menuClicked:"), Str(entry.Key));
                Send(items[i], Sel("setTag:"), (IntPtr)i);
                if (entry.Click is not null) Send(items[i], Sel("setTarget:"), handler);
                else Send(items[i], Sel("setEnabled:"), IntPtr.Zero);
                SetMenuSymbol(items[i], entry.Title);
            }
            Send(menu, Sel("addItem:"), items[i]);
        }

        // statusItemWithLength: NSVariableStatusItemLength (-1). The item must stay referenced or the icon disappears.
        var bar = Send(Cls("NSStatusBar"), Sel("systemStatusBar"));
        var item = Send(bar, Sel("statusItemWithLength:"), -1.0);
        Send(item, Sel("retain"));
        try
        {
            var button = Send(item, Sel("button"));
            var bundle = Send(Cls("NSBundle"), Sel("mainBundle"));
            var markPath = Send(bundle, Sel("pathForResource:ofType:"), Str("OrbitMenu"), Str("pdf"));
            var image = markPath == IntPtr.Zero ? IntPtr.Zero :
                Send(Send(Cls("NSImage"), Sel("alloc")), Sel("initWithContentsOfFile:"), markPath);
            if (image == IntPtr.Zero)
                image = Send(Cls("NSImage"), Sel("imageWithSystemSymbolName:accessibilityDescription:"), Str("iphone"), Str("Orbit Deck"));
            if (image != IntPtr.Zero)
            {
                Send(image, Sel("setTemplate:"), (IntPtr)1); // follows the menu bar's light/dark tint
                Send(button, Sel("setImage:"), image);
                Send(button, Sel("setAccessibilityLabel:"), Str("Orbit Deck"));
                Send(button, Sel("setToolTip:"), Str("Orbit Deck"));
            }
            else Send(button, Sel("setTitle:"), Str("Orbit Deck"));
            Send(item, Sel("setMenu:"), menu);

            Send(app, Sel("finishLaunching"));
            // While the menu is open, sendEvent: stays inside AppKit's menu tracking, so a stop (SIGTERM, a restart from the
            // settings, an update) would wait until the menu is closed: close it from the main thread when the host stops.
            using var wake = stopping.Register(CloseMenu);
            var mode = Str("kCFRunLoopDefaultMode");
            var shown = new string?[entries.Length];
            var failed = new bool[entries.Length];
            for (var tick = 0; !hostStopped() && !_quitting; tick++)
            {
                var pool = objc_autoreleasePoolPush();
                try
                {
                    if (tick % 2 == 0) Refresh(items, shown, failed);
                    var until = Send(Cls("NSDate"), Sel("dateWithTimeIntervalSinceNow:"), 0.5);
                    var ev = SendEvent(app, Sel("nextEventMatchingMask:untilDate:inMode:dequeue:"), ulong.MaxValue, until, mode, 1);
                    if (ev != IntPtr.Zero) Send(app, Sel("sendEvent:"), ev);
                    if (!hostStopped() && MainActions.TryDequeue(out var action)) Guard(action);
                }
                finally { objc_autoreleasePoolPop(pool); }
            }
        }
        finally
        {
            // also when something above threw: an icon with no event loop behind it would just sit in the menu bar, dead
            Send(bar, Sel("removeStatusItem:"), item);
        }
    }

    // Native AppKit menu, like Orbit Click. Symbols are templates so system appearance,
    // accessibility, selection, and menu tracking remain native. Missing symbols simply fall back to text.
    private static void SetMenuSymbol(IntPtr item, string title)
    {
        string? symbol = title switch
        {
            "Aguardando celular…" => "iphone",
            "Ajustes…" => "gearshape",
            "Orbit Deck · Desk" => "desktopcomputer",
            "Orbit Deck · Eco" => "leaf",
            "Orbit Link · Desativado" => "link",
            "Orbit Link…" => "link.circle",
            "Desativar Orbit Link" => "link.badge.minus",
            "Orbit Deck · Gaming (Encerrar)" => "gamecontroller",
            "Instalar atualização" => "arrow.down.circle",
            "Buscar atualizações…" => "arrow.triangle.2.circlepath",
            "Reiniciar Orbit Deck" => "arrow.clockwise",
            "Exibir registro" => "doc.text",
            "Abrir pasta de configurações" => "folder",
            "Iniciar ao entrar" => "person.crop.circle",
            "Encerrar Orbit Deck" => "power",
            _ => null
        };
        if (symbol is null) return;
        var image = Send(Cls("NSImage"), Sel("imageWithSystemSymbolName:accessibilityDescription:"), Str(symbol), Str(title));
        if (image == IntPtr.Zero) return;
        Send(image, Sel("setTemplate:"), (IntPtr)1);
        Send(item, Sel("setImage:"), image);
    }

    /// <summary>Ends menu tracking on the main thread (the menu may be open); any thread may call it. A no-op with no menu open.</summary>
    private static void CloseMenu()
    {
        if (_menu == IntPtr.Zero) return;
        try
        {
            // the modes menu tracking runs in: it is not the default one, and "common modes" are not accepted here
            var modes = Send(Cls("NSMutableArray"), Sel("array"));
            foreach (var mode in new[] { "kCFRunLoopDefaultMode", "NSEventTrackingRunLoopMode", "NSModalPanelRunLoopMode" }) Send(modes, Sel("addObject:"), Str(mode));
            SendMainThread(_handler, Sel("performSelectorOnMainThread:withObject:waitUntilDone:modes:"), Sel("closeMenu:"), IntPtr.Zero, 0, modes);
        }
        catch (Exception ex) { _log?.LogDebug(ex, "menu bar: could not close the menu"); }
    }

    /// <summary>Applies the dynamic title, visibility, check mark and enabled state of every entry; only a changed title is set again.</summary>
    private static void Refresh(IntPtr[] items, string?[] shown, bool[] failed)
    {
        for (var i = 0; i < _entries.Length; i++)
        {
            var entry = _entries[i];
            if (entry.IsSeparator) continue;
            try
            {
                if (entry.DynamicTitle is { } title && title() is var text && text != shown[i])
                {
                    shown[i] = text;
                    Send(items[i], Sel("setTitle:"), Str(text));
                }
                if (entry.Visible is { } visible) Send(items[i], Sel("setHidden:"), visible() ? IntPtr.Zero : (IntPtr)1);
                if (entry.Checked is { } check) Send(items[i], Sel("setState:"), check() ? (IntPtr)1 : IntPtr.Zero);
                if (entry.Enabled is { } enabled) Send(items[i], Sel("setEnabled:"), enabled() ? (IntPtr)1 : IntPtr.Zero);
            }
            catch (Exception ex)
            {
                // once per entry: this runs every second
                if (!failed[i]) _log?.LogWarning(ex, "menu bar: could not update \"{Title}\"", entry.Title);
                failed[i] = true;
            }
        }
    }

    /// <summary>Opens a URL, file or folder with the system's default application.</summary>
    internal static void OpenUrl(string target)
    {
        var start = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false };
        start.ArgumentList.Add(target);
        // open hands the target to Launch Services and returns at once; only the handle is kept, and released here
        using var _ = Process.Start(start);
    }

    /// <summary>The status line: a phone over Wi-Fi counts as connected too, as in the settings (#1161).</summary>
    internal static string PhoneTitle(string? via) => via switch
    {
        null => "Aguardando celular…",
        "USB" => "Celular conectado",
        _ => $"Celular conectado ({via})",
    };

    /// <summary>The menu: what the agent is doing, and what the user can ask of it.</summary>
    internal static MenuEntry[] Entries(AdbReverse adb, UpdateService updates, IHostApplicationLifetime life, string settingsUrl, string configDir)
    {
        static void Open(string target) => OpenUrl(target);
        var app = UpdateService.BundleDir(AppContext.BaseDirectory);
        var power = OrbitPowerProfile.Load(configDir);
        var link = OrbitLink.Shared;
        void SelectPower(bool eco)
        {
            if (power.Eco == eco) return;
            OrbitPowerProfile.Save(configDir, eco);
            AppRestart.Requested = true;
            life.StopApplication();
        }
        return
        [
            new("Orbit Deck " + AppPaths.Version),
            new("Aguardando celular…", DynamicTitle: () => PhoneTitle(ApprovalStore.LinkVia(adb.Connected))),
            MenuEntry.Separator,
            new("Ajustes…", () => Open(settingsUrl), Key: ","),
            MenuEntry.Separator,
            new("Orbit Deck · Desk", () => SelectPower(false), Checked: () => !power.Eco),
            new("Orbit Deck · Eco", () => SelectPower(true), Checked: () => power.Eco),
            MenuEntry.Separator,
            new("Orbit Link · Desativado", DynamicTitle: () => link.Status().State switch
            {
                "pending" => "Orbit Link · Compare o código no Galaxy",
                "starting" => "Orbit Link · Iniciando…",
                "armed" => "Orbit Link · Pronto",
                "active" => "Orbit Link · Controle ativo",
                _ => "Orbit Link · Desativado (inicie no Galaxy)"
            }),
            new("Orbit Link…", () => MainActions.Enqueue(() => ShowLinkDialog(link))),
            new("Desativar Orbit Link", link.Stop, Visible: () => link.Status().State is "pending" or "starting" or "armed" or "active"),
            new("Orbit Deck · Gaming (Encerrar)", () => { _quitting = true; AppRestart.Requested = false; life.StopApplication(); }),
            MenuEntry.Separator,
            new("Instalar atualização", () => _ = updates.ApplyAsync(), DynamicTitle: () => "Instalar atualização " + updates.Status().Latest,
                Visible: () => updates.Status() is { AgentUpdate: true } or { AppUpdate: true }),
            new("Buscar atualizações…", () => _ = updates.CheckAsync()),
            new("Reiniciar Orbit Deck", () => { AppRestart.Requested = true; life.StopApplication(); }),
            MenuEntry.Separator,
            new("Exibir registro", () => Open(AppPaths.LogPath)),
            new("Abrir pasta de configurações", () => Open(configDir)),
            // read again each time it is drawn: setup.sh may have been run, or removed, since the menu was built
            new("Iniciar ao entrar", app is null ? null : () => { if (!MacLoginItem.OtherLoginItem) MacLoginItem.Set(!MacLoginItem.Enabled); },
                DynamicTitle: () => MacLoginItem.OtherLoginItem ? "Iniciar ao entrar (configurado pelo setup.sh)" : "Iniciar ao entrar",
                Checked: () => MacLoginItem.Enabled || MacLoginItem.OtherLoginItem, Enabled: () => app is not null && !MacLoginItem.OtherLoginItem),
            MenuEntry.Separator,
            new("Encerrar Orbit Deck", () => { _quitting = true; life.StopApplication(); }, Key: "q"),
        ];
    }

    // Run only on the AppKit main thread, after menu tracking returns. No browser/network approval surface.
    private static int LinkAlert(string title, string detail, params string[] buttons)
    {
        var alert = Send(Send(Cls("NSAlert"), Sel("alloc")), Sel("init"));
        if (alert == IntPtr.Zero) return -1;
        try
        {
            Send(alert, Sel("setMessageText:"), Str(title));
            Send(alert, Sel("setInformativeText:"), Str(detail));
            for (var i=0; i<buttons.Length; i++)
            {
                var button=Send(alert, Sel("addButtonWithTitle:"), Str(buttons[i]));
                // Escape/Return must not approve: explicit side selection is required.
                Send(button, Sel("setKeyEquivalent:"), Str(i==0 ? "\\u001b" : ""));
            }
            Send(_app, Sel("activateIgnoringOtherApps:"), (IntPtr)1);
            _modalOpen=true;
            return (int)Send(alert, Sel("runModal"));
        }
        finally { _modalOpen=false; Send(alert, Sel("release")); }
    }
    private static void ShowLinkDialog(OrbitLink link)
    {
        var status=link.Status();
        if (status.State!="pending" || status.Code is not { } code)
        {
            var description=status.State switch
            {
                "starting" => "A sessão está iniciando.",
                "armed" => OrbitLink.ApprovalMessage(null),
                "active" => "Controle ativo no Galaxy. Escape encerra a sessão.",
                _ => "Abra a central de páginas no Galaxy e ative o Orbit Link. Depois volte a esta janela para comparar o código."
            };
            var running=status.State is "starting" or "armed" or "active";
            if (running)
            {
                if (LinkAlert("Orbit Link",description,"Fechar","Encerrar sessão")==1001) link.Stop();
            }
            else LinkAlert("Orbit Link",description,"Fechar");
            return;
        }
        var choice=LinkAlert("Orbit Link · "+code,
            "Confirme somente se o mesmo código aparece no Galaxy que você está usando. Escolha o lado em que o Galaxy está em relação ao Mac.",
            "Cancelar","Galaxy à esquerda","Galaxy à direita");
        if (choice is not (1001 or 1002)) return;
        _ = Task.Run(async () =>
        {
            string? problem;
            try { problem=await link.ApproveAsync(code, choice==1001?"left":"right"); }
            catch { problem="native"; }
            MainActions.Enqueue(() => LinkAlert(problem is null?"Orbit Link · Pronto":"Orbit Link · Não iniciou",
                OrbitLink.ApprovalMessage(problem),"Fechar"));
        });
    }

    private static void Guard(Action action)
    {
        try { action(); } catch (Exception ex) { _log?.LogWarning(ex, "menu bar: an action failed"); }
    }
}

/// <summary>
/// "Iniciar ao entrar" for PhoneBox.app: a launchd agent that opens the app when the user logs in. setup.sh's own agent
/// (net.oxog.phonebox.agent) is a different thing and takes precedence; running both would start two instances (setup.sh
/// and install.sh remove this one, and the menu greys the item out while the other exists).
/// It opens the app by its bundle identifier, not by the path it had when the item was ticked: that path may be a mounted
/// disk image or an App Translocation folder, and the app may be moved later.
/// </summary>
internal static class MacLoginItem
{
    internal const string Label = "net.oxog.phonebox.app";
    internal static readonly string Plist = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", Label + ".plist");
    internal static readonly string SetupScriptPlist = Path.Combine(Path.GetDirectoryName(Plist)!, "net.oxog.phonebox.agent.plist");

    internal const string BundleId = "net.oxog.phonebox.agent";

    internal static bool Enabled => File.Exists(Plist);
    internal static bool OtherLoginItem => File.Exists(SetupScriptPlist);

    /// <summary>Takes effect at the next login; the app that is running now is left alone.</summary>
    internal static void Set(bool on)
    {
        if (!on) { File.Delete(Plist); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(Plist)!);
        File.WriteAllText(Plist, PlistText());
    }

    internal static string PlistText() => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0"><dict>
          <key>Label</key><string>{Label}</string>
          <key>ProgramArguments</key><array><string>/usr/bin/open</string><string>-b</string><string>{BundleId}</string></array>
          <key>RunAtLoad</key><true/>
        </dict></plist>
        """;
}
