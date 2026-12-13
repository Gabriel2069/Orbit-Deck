// Orbit Deck native icon, derived from branding/orbit-deck/app-icon.svg.
// Build on macOS using iconutil; internal resource filename is retained for updater compatibility.
import AppKit
import ImageIO
import UniformTypeIdentifiers

func hex(_ value: UInt32) -> CGColor {
    CGColor(srgbRed: CGFloat((value >> 16) & 255) / 255, green: CGFloat((value >> 8) & 255) / 255, blue: CGFloat(value & 255) / 255, alpha: 1)
}

func render(pixels: Int) -> CGImage {
    let space = CGColorSpace(name: CGColorSpace.sRGB)!
    let ctx = CGContext(data: nil, width: pixels, height: pixels, bitsPerComponent: 8, bytesPerRow: 0, space: space,
                        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.setAllowsAntialiasing(true)
    ctx.interpolationQuality = .high
    // work in a 1024 x 1024 canvas with the origin at the top left, like the SVG the artwork came from
    ctx.scaleBy(x: CGFloat(pixels) / 1024, y: CGFloat(pixels) / 1024)
    ctx.translateBy(x: 0, y: 1024)
    ctx.scaleBy(x: 1, y: -1)

    func linear(_ colors: [UInt32], _ stops: [CGFloat], _ start: CGPoint, _ end: CGPoint) {
        let g = CGGradient(colorsSpace: space, colors: colors.map { hex($0) } as CFArray, locations: stops)!
        ctx.drawLinearGradient(g, start: start, end: end, options: [.drawsBeforeStartLocation, .drawsAfterEndLocation])
    }
    let tile = CGPath(roundedRect: CGRect(x: 100, y: 100, width: 824, height: 824), cornerWidth: 192, cornerHeight: 192, transform: nil)
    ctx.saveGState()
    ctx.addPath(tile); ctx.clip()
    linear([0x405B91, 0x0D1933, 0x081124, 0x244D90], [0, 0.31, 0.72, 1], CGPoint(x: 100, y: 100), CGPoint(x: 858, y: 924))
    let glow = CGGradient(colorsSpace: space, colors: [hex(0x73B6FF).copy(alpha: 0.76)!, hex(0x3472CD).copy(alpha: 0.2)!, hex(0x11244C).copy(alpha: 0)!] as CFArray, locations: [0, 0.36, 1])!
    let center = CGPoint(x: 776, y: 866)
    ctx.drawRadialGradient(glow, startCenter: center, startRadius: 0, endCenter: center, endRadius: 552, options: [.drawsAfterEndLocation])
    ctx.saveGState()
    ctx.move(to: CGPoint(x: 100,y: 397))
    ctx.addQuadCurve(to: CGPoint(x: 478,y: 100), control: CGPoint(x: 290,y: 309))
    ctx.addLine(to: CGPoint(x: 290,y: 100))
    ctx.addQuadCurve(to: CGPoint(x: 100,y: 290), control: CGPoint(x: 100,y: 100))
    ctx.closePath(); ctx.clip()
    let sheen = CGGradient(colorsSpace: space, colors: [hex(0xE5F0FF).copy(alpha: 0.48)!, hex(0x87AEF4).copy(alpha: 0)!] as CFArray, locations: [0,1])!
    ctx.drawLinearGradient(sheen, start: CGPoint(x:100,y:100), end: CGPoint(x:402,y:397), options: [.drawsBeforeStartLocation,.drawsAfterEndLocation])
    ctx.restoreGState()
    ctx.restoreGState()
    ctx.saveGState()
    ctx.addPath(CGPath(roundedRect: CGRect(x: 103,y: 103,width: 818,height: 818), cornerWidth: 189,cornerHeight: 189,transform:nil))
    ctx.setLineWidth(6); ctx.replacePathWithStrokedPath(); ctx.clip()
    linear([0xE2F0FF,0x526A9C,0x354E79,0xA2D8FF], [0,0.32,0.66,1], CGPoint(x:103,y:103), CGPoint(x:921,y:921))
    ctx.restoreGState()
    ctx.setStrokeColor(hex(0xC2DCFF).copy(alpha: 0.17)!)
    ctx.setLineWidth(2)
    ctx.addPath(CGPath(roundedRect: CGRect(x:114,y:114,width:796,height:796),cornerWidth:181,cornerHeight:181,transform:nil));ctx.strokePath()

    ctx.translateBy(x:236,y:247);ctx.scaleBy(x:2.16,y:2.16)
    let ring = CGMutablePath()
    ring.move(to:CGPoint(x:42,y:171))
    ring.addCurve(to:CGPoint(x:29,y:120),control1:CGPoint(x:32,y:155),control2:CGPoint(x:29,y:139))
    ring.addCurve(to:CGPoint(x:128,y:27),control1:CGPoint(x:29,y:66),control2:CGPoint(x:72,y:27))
    ring.addCurve(to:CGPoint(x:227,y:124),control1:CGPoint(x:184,y:27),control2:CGPoint(x:227,y:69))
    ring.addCurve(to:CGPoint(x:141,y:211),control1:CGPoint(x:227,y:180),control2:CGPoint(x:190,y:211))
    ring.addLine(to:CGPoint(x:64,y:211))
    let stem = CGMutablePath();stem.move(to:CGPoint(x:125,y:211));stem.addLine(to:CGPoint(x:125,y:131))
    for (path,width) in [(ring,CGFloat(34)),(stem,CGFloat(30))] {
        ctx.saveGState();ctx.addPath(path);ctx.setLineWidth(width);ctx.setLineCap(.round);ctx.setLineJoin(.round)
        ctx.replacePathWithStrokedPath();ctx.clip()
        linear([0xF2F8FF,0xBBD0F1,0x617EAE,0xB0D4FF,0xE2F3FF], [0,0.29,0.59,0.86,1], CGPoint(x:26,y:22), CGPoint(x:230,y:228))
        ctx.restoreGState()
    }
    return ctx.makeImage()!
}

func writePNG(_ image: CGImage, to path: String) {
    let destination = CGImageDestinationCreateWithURL(URL(fileURLWithPath: path) as CFURL, UTType.png.identifier as CFString, 1, nil)!
    CGImageDestinationAddImage(destination, image, nil)
    guard CGImageDestinationFinalize(destination) else { fatalError("could not write \(path)") }
}

let out = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "packaging/macos/PhoneBox.icns"
let iconset = NSTemporaryDirectory() + "PhoneBox-\(ProcessInfo.processInfo.processIdentifier).iconset"
try FileManager.default.createDirectory(atPath: iconset, withIntermediateDirectories: true)
for (name, pixels) in [("icon_16x16", 16), ("icon_16x16@2x", 32), ("icon_32x32", 32), ("icon_32x32@2x", 64),
                       ("icon_128x128", 128), ("icon_128x128@2x", 256), ("icon_256x256", 256), ("icon_256x256@2x", 512),
                       ("icon_512x512", 512), ("icon_512x512@2x", 1024)] {
    writePNG(render(pixels: pixels), to: "\(iconset)/\(name).png")
}
let tool = Process()
tool.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil")
tool.arguments = ["-c", "icns", iconset, "-o", out]
try tool.run()
tool.waitUntilExit()
try? FileManager.default.removeItem(atPath: iconset)
guard tool.terminationStatus == 0 else { fatalError("iconutil failed") }
print("wrote \(out)")
