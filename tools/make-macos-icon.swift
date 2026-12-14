// Orbit Deck native icon, derived from branding/orbit-deck/app-icon.svg.
// Build on macOS using iconutil; internal resource filename is retained for updater compatibility.
import AppKit
import ImageIO
import UniformTypeIdentifiers

func hex(_ value: UInt32) -> CGColor {
    CGColor(srgbRed: CGFloat((value >> 16) & 255) / 255, green: CGFloat((value >> 8) & 255) / 255, blue: CGFloat(value & 255) / 255, alpha: 1)
}

// Shared geometry for the application icon and native status-item template.
func deckPaths() -> (CGMutablePath, CGMutablePath) {
    let ring = CGMutablePath()
    ring.move(to:CGPoint(x:42,y:171))
    ring.addCurve(to:CGPoint(x:29,y:120),control1:CGPoint(x:32,y:155),control2:CGPoint(x:29,y:139))
    ring.addCurve(to:CGPoint(x:128,y:27),control1:CGPoint(x:29,y:66),control2:CGPoint(x:72,y:27))
    ring.addCurve(to:CGPoint(x:227,y:124),control1:CGPoint(x:184,y:27),control2:CGPoint(x:227,y:69))
    ring.addCurve(to:CGPoint(x:141,y:211),control1:CGPoint(x:227,y:180),control2:CGPoint(x:190,y:211))
    ring.addLine(to:CGPoint(x:64,y:211))
    let stem = CGMutablePath();stem.move(to:CGPoint(x:125,y:211));stem.addLine(to:CGPoint(x:125,y:131))
    return (ring, stem)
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
    // Leave the canvas transparent; only the approved symbol is drawn.
    ctx.translateBy(x:122.88,y:122.88);ctx.scaleBy(x:3.04,y:3.04)
    let (ring, stem) = deckPaths()
    for (path,width) in [(ring,CGFloat(30.72)),(stem,CGFloat(30.72))] {
        ctx.saveGState();ctx.addPath(path);ctx.setLineWidth(width);ctx.setLineCap(.round);ctx.setLineJoin(.round)
        ctx.replacePathWithStrokedPath();ctx.clip()
        linear([0xA8D1FF,0x3D63A6], [0,1], .zero, CGPoint(x:256,y:256))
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

// Generate the menu PDF in the same build instead of copying a historical binary.
if CommandLine.arguments.count > 2 {
    let url = URL(fileURLWithPath: CommandLine.arguments[2]) as CFURL
    var bounds = CGRect(x: 0, y: 0, width: 18, height: 18)
    guard let pdf = CGContext(url, mediaBox: &bounds, nil) else { fatalError("Could not create menu PDF") }
    pdf.beginPDFPage(nil)
    pdf.translateBy(x: 0, y: 18)
    pdf.scaleBy(x: 18.0/256, y: -18.0/256)
    let (ring, stem) = deckPaths()
    pdf.setStrokeColor(CGColor(gray: 0, alpha: 1))
    pdf.setLineWidth(30.72)
    pdf.setLineCap(.round); pdf.setLineJoin(.round)
    pdf.addPath(ring); pdf.addPath(stem); pdf.strokePath()
    pdf.endPDFPage(); pdf.closePDF()
    print("wrote approved 18pt Orbit menu template")
}
