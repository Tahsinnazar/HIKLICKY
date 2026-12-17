// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "HiKlickeyShell",
    platforms: [.macOS(.v14)],
    targets: [
        .executableTarget(
            name: "HiKlickeyShell",
            path: "Sources/HiKlickeyShell",
            linkerSettings: [.linkedFramework("Carbon")]
        )
    ]
)
