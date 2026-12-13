using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace PhoneBox.Agent;

// Session-scoped input only; no persistence, broadcasting, logging, or native tap until local approval.
internal sealed class OrbitLink
{
    internal static OrbitLink Shared { get; } = new();
    internal sealed record LinkStatus(string State, string? Code, string? Device);
    internal sealed record Frame(string Kind, double X=0, double Y=0, int Dy=0, string? Text=null, int Key=0);
    private readonly object _gate = new();
    private readonly List<Frame> _frames = new(128);
    private string? _device, _secret, _code;
    private bool _approved, _active, _left = true, _polling, _tapRunning, _pressed;
    private int _width, _height;
    private long _expires, _lease;
    private double _x, _y, _minX, _maxX;
    private long _nextDisplays, _nextSafetyCheck;
    private readonly uint[] _displays = new uint[32];
    private TaskCompletionSource<bool>? _wake;
    private long Now => Environment.TickCount64;
    private bool Valid => _secret is not null && Now < _expires && Now < _lease;
    private string State => !Valid ? "off" : !_approved ? "pending" : _active ? "active" : "armed";
    internal LinkStatus Status()
    {
        lock (_gate) { if (!Valid) StopLocked(); return new(OperatingSystem.IsMacOS() ? State : "unavailable", _code, _device); }
    }
    internal IResult Request(string device, int width, int height)
    {
        lock (_gate)
        {
            if (!OperatingSystem.IsMacOS() || !PhoneRegistry.IsValidId(device) || width is < 160 or > 4096 || height is < 160 or > 4096)
                return Results.BadRequest();
            if (Valid || _tapRunning) return Results.Conflict();
            StopLocked();
            _device=device; _width=width; _height=height;
            _secret=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _code=RandomNumberGenerator.GetInt32(100000,1000000).ToString();
            _expires=Now+90000; _lease=Now+5000;
            return Results.Json(new { secret=_secret, code=_code });
        }
    }
    internal bool Approve(string? code, string? side)
    {
        lock (_gate)
        {
            if (!OperatingSystem.IsMacOS() || !Valid || _approved || _tapRunning || code != _code || side is not ("left" or "right") || AXIsProcessTrusted()==0 || MacSessionLock.IsLocked()!=false) return false;
            _left=side=="left"; _approved=true; _expires=Now+30*60*1000; _tapRunning=true;
            _nextDisplays=0; _nextSafetyCheck=0;
            new Thread(RunTap) { IsBackground=true, Name="Orbit Link" }.Start();
            _wake?.TrySetResult(true);
            return true;
        }
    }
    private bool Matches(string device, string secret) =>
        Valid && _device == device && _secret is { } actual && secret.Length==64 &&
        CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(actual),System.Text.Encoding.ASCII.GetBytes(secret));
    internal async Task<IResult> Poll(string device, string secret, Func<bool> authorized, CancellationToken ct)
    {
        Task wait;
        lock (_gate)
        {
            if (!Matches(device,secret)) return Results.StatusCode(403);
            if (_polling) return Results.Conflict();
            _polling=true; _lease=Now+5000;
            _wake=new(TaskCreationOptions.RunContinuationsAsynchronously);
            wait=_frames.Count>0 ? Task.CompletedTask : _wake.Task;
        }
        try
        {
            await Task.WhenAny(wait,Task.Delay(900,ct));
            // Batch motion and preserve button/key ordering; never exceed roughly 30 frames per second.
            await Task.Delay(34,ct);
            lock (_gate)
            {
                if (!authorized() || !Matches(device,secret)) return Results.StatusCode(403);
                var frames=_frames.ToArray(); _frames.Clear();
                return Results.Json(new { state=State, events=frames });
            }
        }
        catch (OperationCanceledException) { return Results.StatusCode(408); }
        finally { lock (_gate) { _polling=false; _wake=null; } }
    }
    internal bool End(string device, string secret)
    {
        lock (_gate) { if (!Matches(device,secret)) return false; StopLocked(); return true; }
    }
    internal void Stop() { lock (_gate) StopLocked(); }
    private void StopLocked()
    {
        _secret=null; _device=null; _code=null; _approved=false; _active=false; _pressed=false;
        _frames.Clear(); _wake?.TrySetResult(true);
    }
    private void Enqueue(Frame frame)
    {
        if (frame.Kind=="move" && _frames.Count>0 && _frames[^1].Kind=="move") _frames[^1]=frame;
        else if (_frames.Count>=128) { StopLocked(); return; }
        else _frames.Add(frame);
        _wake?.TrySetResult(true);
    }
    internal static bool AtEdge(bool left,double x,double delta,double min,double max) =>
        left ? x<=min+1 && delta<0 : x>=max-2 && delta>0;
    internal static bool CrossingBack(bool left,double x,double delta,int width) =>
        left ? x+delta>=width && delta>0 : x+delta<0 && delta<0;
    private void RunTap()
    {
        nint tap=0, source=0, mode=0;
        TapCallback callback=OnEvent;
        try
        {
            // Session event tap: never captures key text while the Mac has control.
            ulong mask=0;
            foreach (int type in new[]{1,2,3,4,5,6,7,10,11,12,22,25,26,27}) mask |= 1UL<<type;
            tap=CGEventTapCreate(1,0,0,mask,callback,0);
            if(tap==0) return;
            source=CFMachPortCreateRunLoopSource(0,tap,0);
            mode=CFStringCreateWithCString(0,"kCFRunLoopDefaultMode",0x08000100);
            if(source==0 || mode==0) return;
            CFRunLoopAddSource(CFRunLoopGetCurrent(),source,mode);
            CGEventTapEnable(tap,true);
            while(true)
            {
                lock(_gate)
                {
                    if(!Valid || !_approved) break;
                    if(Now>=_nextSafetyCheck)
                    {
                        _nextSafetyCheck=Now+200;
                        if(MacSessionLock.IsLocked()!=false || AXIsProcessTrusted()==0 || IsSecureEventInputEnabled()) break;
                    }
                }
                CFRunLoopRunInMode(mode,0.2,true);
            }
        }
        catch { /* no event data in logs; fail open for the Mac */ }
        finally
        {
            if(tap!=0) CGEventTapEnable(tap,false);
            if(source!=0) CFRelease(source);
            if(tap!=0) CFRelease(tap);
            if(mode!=0) CFRelease(mode);
            GC.KeepAlive(callback);
            lock(_gate) { StopLocked(); _tapRunning=false; }
        }
    }
    private nint OnEvent(nint proxy,uint type,nint ev,nint user)
    {
        try
        {
            lock(_gate)
            {
                if(!Valid || !_approved) { StopLocked(); return ev; }
                if(type>=0xfffffffe) { StopLocked(); return ev; } // tap disabled by timeout/user input
                if(type==10 && CGEventGetIntegerValueField(ev,9)==53) { StopLocked(); return ev; } // Escape always returns Mac control
                if(!_active)
                {
                    if(type!=5) return ev;
                    var flags=CGEventGetFlags(ev);
                    if((flags & 0x1e0000UL)!=0 || CGEventSourceButtonState(1,0) || CGEventSourceButtonState(1,1)) return ev;
                    var p=CGEventGetLocation(ev);
                    var dx=CGEventGetIntegerValueField(ev,4);
                    if(Now>=_nextDisplays)
                    {
                        _nextDisplays=Now+1000;
                        _minX=double.PositiveInfinity; _maxX=double.NegativeInfinity;
                        if(CGGetActiveDisplayList((uint)_displays.Length,_displays,out var count)!=0 || count==0) { StopLocked(); return ev; }
                        for(int i=0;i<Math.Min(count,(uint)_displays.Length);i++) { var r=CGDisplayBounds(_displays[i]); _minX=Math.Min(_minX,r.X); _maxX=Math.Max(_maxX,r.X+r.W); }
                    }
                    if(!AtEdge(_left,p.X,dx,_minX,_maxX)) return ev;
                    if(MacSessionLock.IsLocked()!=false || IsSecureEventInputEnabled()) { StopLocked(); return ev; }
                    _active=true; _x=_left?_width-2:1; _y=_height/2.0;
                    Enqueue(new("move",_x,_y)); return 0;
                }
                if(type==12)
                {
                    // Command, control and option are Mac shortcuts, not remote input. Shift may modify typed text.
                    if((CGEventGetFlags(ev)&0x1c0000UL)!=0) StopLocked();
                    return ev;
                }
                if(type==5 || type==6)
                {
                    var dx=(double)CGEventGetIntegerValueField(ev,4); var dy=(double)CGEventGetIntegerValueField(ev,5);
                    if(!_pressed && CrossingBack(_left,_x,dx,_width))
                    {
                        _active=false; _frames.Clear(); Enqueue(new("leave")); return ev;
                    }
                    _x=Math.Clamp(_x+dx,0,_width-1); _y=Math.Clamp(_y+dy,0,_height-1);
                    Enqueue(new("move",_x,_y)); return 0;
                }
                if(type==1 || type==2) { _pressed=type==1; Enqueue(new(_pressed?"down":"up",_x,_y)); return 0; }
                if(type==22) { Enqueue(new("scroll",_x,_y,(int)Math.Clamp(-CGEventGetIntegerValueField(ev,11)*18,-240,240))); return 0; }
                if(type==10)
                {
                    if(MacSessionLock.IsLocked()!=false || IsSecureEventInputEnabled() || (CGEventGetFlags(ev)&0x1c0000UL)!=0) { StopLocked(); return ev; }
                    var key=(int)CGEventGetIntegerValueField(ev,9);
                    var chars=new ushort[20];
                    CGEventKeyboardGetUnicodeString(ev,(nuint)chars.Length,out var length,chars);
                    var count=(int)(length>(nuint)chars.Length?(nuint)chars.Length:length);
                    var text=new string(chars.Take(count).Select(c=>(char)c).ToArray());
                    Enqueue(new("key",Text:text,Key:key)); return 0;
                }
                if(type==11 || type==3 || type==4 || type==7 || type==25 || type==26 || type==27) return 0;
                return ev;
            }
        }
        catch { Stop(); return ev; }
    }
    private const string CG="/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CF="/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string AX="/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
    [StructLayout(LayoutKind.Sequential)] private struct Point { public double X,Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public double X,Y,W,H; }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint TapCallback(nint proxy,uint type,nint ev,nint user);
    [DllImport(CG)] private static extern nint CGEventTapCreate(uint location,uint placement,uint options,ulong mask,TapCallback callback,nint user);
    [DllImport(CG)] private static extern void CGEventTapEnable(nint tap,[MarshalAs(UnmanagedType.U1)]bool enabled);
    [DllImport(CG)] private static extern Point CGEventGetLocation(nint ev);
    [DllImport(CG)] private static extern long CGEventGetIntegerValueField(nint ev,uint field);
    [DllImport(CG)] private static extern ulong CGEventGetFlags(nint ev);
    [DllImport(CG)] [return:MarshalAs(UnmanagedType.U1)] private static extern bool CGEventSourceButtonState(uint state,uint button);
    [DllImport(CG)] private static extern int CGGetActiveDisplayList(uint max,[Out]uint[] displays,out uint count);
    [DllImport(CG)] private static extern Rect CGDisplayBounds(uint display);
    [DllImport(CG)] private static extern void CGEventKeyboardGetUnicodeString(nint ev,nuint max,out nuint actual,[Out]ushort[] text);
    [DllImport(CF)] private static extern nint CFMachPortCreateRunLoopSource(nint allocator,nint port,nint order);
    [DllImport(CF)] private static extern nint CFRunLoopGetCurrent();
    [DllImport(CF)] private static extern void CFRunLoopAddSource(nint loop,nint source,nint mode);
    [DllImport(CF)] private static extern int CFRunLoopRunInMode(nint mode,double seconds,[MarshalAs(UnmanagedType.U1)]bool returnAfterSource);
    [DllImport(CF,CharSet=CharSet.Ansi)] private static extern nint CFStringCreateWithCString(nint allocator,string text,uint encoding);
    [DllImport(CF)] private static extern void CFRelease(nint value);
    [DllImport(AX)] private static extern byte AXIsProcessTrusted();
    [DllImport("/System/Library/Frameworks/Carbon.framework/Versions/A/Frameworks/HIToolbox.framework/Versions/A/HIToolbox")]
    [return:MarshalAs(UnmanagedType.U1)] private static extern bool IsSecureEventInputEnabled();
}
