//
//  HiKlickeyConfigurationTests.swift
//  HiKlickeyTests
//
//  Bring your own key: the user's provider keys from shell.json travel as headers and reach the
//  CLI under HiKlickey names, never as OPENAI_API_KEY.
//

import Foundation
import Testing
@testable import HiKlickey

struct HiKlickeyConfigurationTests {
    @Test func anOwnKeyIsEnoughForModelCallsWithNoAccount() {
        var settings = HiKlickeyShellSettings()
        settings.openaiApiKey = " sk-user "
        settings.anthropicApiKey = ""
        #expect(HiKlickeyConfiguration.usesOwnKeys(settings))
        #expect(HiKlickeyConfiguration.isConfigured(settings))
        var anthropicOnly = HiKlickeyShellSettings()
        anthropicOnly.anthropicApiKey = "ak-user"
        #expect(HiKlickeyConfiguration.isConfigured(anthropicOnly))
        var signedIn = HiKlickeyShellSettings()
        signedIn.token = "tok"
        #expect(HiKlickeyConfiguration.isConfigured(signedIn))
        #expect(!HiKlickeyConfiguration.usesOwnKeys(HiKlickeyShellSettings()))
        #expect(!HiKlickeyConfiguration.isConfigured(HiKlickeyShellSettings()))
    }

    @Test func cliEnvironmentCarriesTheUserKeysUnderHiKlickeyNames() {
        var settings = HiKlickeyShellSettings()
        settings.openaiApiKey = "sk-user"
        settings.token = "tok"
        let environment = HiKlickeyConfiguration.cliProcessEnvironment(from: settings)
        #expect(environment["HiKlickey_OPENAI_KEY"] == "sk-user")
        #expect(environment["HiKlickey_TOKEN"] == "tok")
        #expect(environment["OPENAI_API_KEY"] == nil)
        #expect(environment["HiKlickey_ANTHROPIC_KEY"] == nil)
    }

    @Test func resolvedCuaDriverBinAnExplicitSettingWins() {
        var settings = HiKlickeyShellSettings()
        settings.cuaDriverBin = " /custom/path/cua-driver "
        let resolved = HiKlickeyConfiguration.resolvedCuaDriverBin(
            from: settings,
            environment: ["CUA_DRIVER_BIN": "/should/be/ignored"],
            isExecutable: { _ in true }
        )
        #expect(resolved == "/custom/path/cua-driver")
    }

    @Test func resolvedCuaDriverBinAnExplicitEmptyStringDisablesIt() {
        var settings = HiKlickeyShellSettings()
        settings.cuaDriverBin = ""
        let resolved = HiKlickeyConfiguration.resolvedCuaDriverBin(
            from: settings,
            environment: ["CUA_DRIVER_BIN": "/should/also/be/ignored"],
            isExecutable: { _ in true }
        )
        #expect(resolved == nil)
    }

    @Test func resolvedCuaDriverBinFallsBackToTheEnvironmentThenAutoDiscovery() {
        let settings = HiKlickeyShellSettings()
        // Unset in shell.json: the environment variable wins next.
        #expect(HiKlickeyConfiguration.resolvedCuaDriverBin(
            from: settings, environment: ["CUA_DRIVER_BIN": "/env/cua-driver"], isExecutable: { _ in true }
        ) == "/env/cua-driver")
        // Neither set: the first candidate the injected check reports executable wins, never the
        // real filesystem (this must pass whether or not CuaDriver happens to be installed here).
        #expect(HiKlickeyConfiguration.resolvedCuaDriverBin(
            from: settings, environment: [:], isExecutable: { $0.hasSuffix("CuaDriver.app/Contents/MacOS/cua-driver") }
        ) == "/Applications/CuaDriver.app/Contents/MacOS/cua-driver")
        // Nothing found anywhere: nil.
        #expect(HiKlickeyConfiguration.resolvedCuaDriverBin(
            from: settings, environment: [:], isExecutable: { _ in false }
        ) == nil)
    }

    @Test func writableRootsReachTheCLIOnlyWhenTheUserSetsThem() {
        // Unset, the agent applies its own default (the home folder); a list here overrides it.
        #expect(HiKlickeyConfiguration.cliProcessEnvironment(from: HiKlickeyShellSettings())["HiKlickey_WRITABLE_ROOTS"] == nil)

        var settings = HiKlickeyShellSettings()
        settings.writableRoots = ["~/Desktop", "/Volumes/Work"]
        let environment = HiKlickeyConfiguration.cliProcessEnvironment(from: settings)
        #expect(environment["HiKlickey_WRITABLE_ROOTS"] == "~/Desktop,/Volumes/Work")
    }

    // MARK: - shell.json permissions

    /// shell.json carries the session token, refresh token, and the user's own provider keys, so a
    /// fresh write must land at 0600 (owner-only), never the OS default of 0644 (world-readable).
    /// Exercises the pure helper against a temp directory rather than the user's real ~/.HiKlickey.
    @Test func writingSettingsProducesAnOwnerOnlyFile() throws {
        let temporaryDirectory = FileManager.default.temporaryDirectory
            .appendingPathComponent("HiKlickey-settings-test-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: temporaryDirectory) }
        let fileURL = temporaryDirectory.appendingPathComponent("shell.json")

        try HiKlickeyConfiguration.writeShellSettingsData(Data("{}".utf8), toFileAt: fileURL)

        let fileAttributes = try FileManager.default.attributesOfItem(atPath: fileURL.path)
        let filePermissions = fileAttributes[.posixPermissions] as? NSNumber
        #expect(filePermissions?.uint16Value == 0o600)

        let directoryAttributes = try FileManager.default.attributesOfItem(atPath: temporaryDirectory.path)
        let directoryPermissions = directoryAttributes[.posixPermissions] as? NSNumber
        #expect(directoryPermissions?.uint16Value == 0o700)
    }

    /// The case that actually matters on a machine that already has a loosely-permissioned
    /// shell.json from before this fix: the very next write must tighten it, not just a fresh file.
    @Test func writingSettingsTightensAnExistingWorldReadableFile() throws {
        let temporaryDirectory = FileManager.default.temporaryDirectory
            .appendingPathComponent("HiKlickey-settings-test-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: temporaryDirectory) }
        try FileManager.default.createDirectory(at: temporaryDirectory, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o755])
        let fileURL = temporaryDirectory.appendingPathComponent("shell.json")
        try FileManager.default.createFile(atPath: fileURL.path, contents: Data("{}".utf8), attributes: [.posixPermissions: 0o644])

        try HiKlickeyConfiguration.writeShellSettingsData(Data("{\"token\":\"tok\"}".utf8), toFileAt: fileURL)

        let fileAttributes = try FileManager.default.attributesOfItem(atPath: fileURL.path)
        #expect((fileAttributes[.posixPermissions] as? NSNumber)?.uint16Value == 0o600)

        let directoryAttributes = try FileManager.default.attributesOfItem(atPath: temporaryDirectory.path)
        #expect((directoryAttributes[.posixPermissions] as? NSNumber)?.uint16Value == 0o700)
    }

    // MARK: - shell.json updates (F-27)

    private func temporarySettingsFile(_ contents: String) throws -> URL {
        let directory = FileManager.default.temporaryDirectory
            .appendingPathComponent("HiKlickey-settings-test-\(UUID().uuidString)", isDirectory: true)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        let fileURL = directory.appendingPathComponent("shell.json")
        try Data(contents.utf8).write(to: fileURL)
        return fileURL
    }

    private func jsonObject(at fileURL: URL) throws -> [String: Any] {
        try #require(try JSONSerialization.jsonObject(with: Data(contentsOf: fileURL)) as? [String: Any])
    }

    /// One wrong-typed field used to make `update` start from the defaults and write them back,
    /// losing every key the person had stored. A file that does not read must be left alone.
    @Test func anUpdateNeverRewritesAFileThatDoesNotDecode() throws {
        let original = #"{"token":"old","sarvamKey":"sk-sarvam","openaiApiKey":"sk-openai","voiceSeconds":"5"}"#
        let fileURL = try temporarySettingsFile(original)
        defer { try? FileManager.default.removeItem(at: fileURL.deletingLastPathComponent()) }

        let written = HiKlickeyConfiguration.update(fileAt: fileURL) { $0.token = "new" }

        #expect(!written)
        #expect(try String(contentsOf: fileURL, encoding: .utf8) == original)
        if case .unreadable = HiKlickeyConfiguration.readSettingsFile(at: fileURL) {} else {
            Issue.record("a wrong-typed field must read as unreadable")
        }
    }

    @Test func anUpdateNeverRewritesAFileThatIsNotJSON() throws {
        let original = "{ token: oops"
        let fileURL = try temporarySettingsFile(original)
        defer { try? FileManager.default.removeItem(at: fileURL.deletingLastPathComponent()) }

        #expect(!HiKlickeyConfiguration.update(fileAt: fileURL) { $0.token = "new" })
        #expect(try String(contentsOf: fileURL, encoding: .utf8) == original)
    }

    /// The change is merged into the file as it is: fields this build does not know (a newer
    /// build's, or the person's own notes) and everything not changed stay exactly as written.
    @Test func anUpdateKeepsFieldsItDoesNotKnow() throws {
        let fileURL = try temporarySettingsFile(#"{"token":"old","sarvamKey":"sk-sarvam","futureSetting":{"depth":2},"refreshToken":"r1"}"#)
        defer { try? FileManager.default.removeItem(at: fileURL.deletingLastPathComponent()) }

        let written = HiKlickeyConfiguration.update(fileAt: fileURL) { settings in
            settings.token = "new"
            settings.refreshToken = nil
        }

        #expect(written)
        let object = try jsonObject(at: fileURL)
        #expect(object["token"] as? String == "new")
        #expect(object["sarvamKey"] as? String == "sk-sarvam")
        #expect((object["futureSetting"] as? [String: Any])?["depth"] as? Int == 2)
        #expect(object["refreshToken"] == nil)
        // Defaults the file never spelled out are not written into it.
        #expect(object["voiceSeconds"] == nil)
    }

    /// A short, hand-written shell.json is a normal file: the missing fields take their defaults.
    @Test func aFileWithOnlySomeFieldsReads() throws {
        let fileURL = try temporarySettingsFile(#"{"token":"tok","sarvamKey":"sk-sarvam"}"#)
        defer { try? FileManager.default.removeItem(at: fileURL.deletingLastPathComponent()) }

        let settings = HiKlickeyConfiguration.load(fileURL: fileURL, environment: [:])
        #expect(settings.token == "tok")
        #expect(settings.sarvamKey == "sk-sarvam")
        #expect(settings.voiceSeconds == 5)
        #expect(settings.backendUrl == HiKlickeyConfiguration.hostedBackendURL)
    }

    /// `BACKEND_URL=… open HiKlickey.app` is for this launch only: a sign-in or refresh must not
    /// write the override into shell.json.
    @Test func environmentOverridesAreNeverWrittenToTheFile() throws {
        let fileURL = try temporarySettingsFile(#"{"token":"old","backendUrl":"https://api.example.com"}"#)
        defer { try? FileManager.default.removeItem(at: fileURL.deletingLastPathComponent()) }
        let environment = ["BACKEND_URL": "http://localhost:8787", "HiKlickey_MODEL": "local-model"]

        #expect(HiKlickeyConfiguration.load(fileURL: fileURL, environment: environment).backendUrl == "http://localhost:8787")
        #expect(HiKlickeyConfiguration.update(fileAt: fileURL) { $0.token = "new" })

        let object = try jsonObject(at: fileURL)
        #expect(object["backendUrl"] as? String == "https://api.example.com")
        #expect(object["model"] == nil)
        #expect(object["token"] as? String == "new")
    }

    @Test func anUpdateCreatesAMissingFile() throws {
        let directory = FileManager.default.temporaryDirectory
            .appendingPathComponent("HiKlickey-settings-test-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let fileURL = directory.appendingPathComponent("shell.json")

        #expect(HiKlickeyConfiguration.update(fileAt: fileURL) { $0.token = "tok" })
        #expect(HiKlickeyConfiguration.load(fileURL: fileURL, environment: [:]).token == "tok")
    }
}
