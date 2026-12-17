import Foundation
import Testing
@testable import HiKlickey

@MainActor
struct EmailAccountFlowTests {
    private let device = String(repeating: "d", count: 64)
    private func json(_ s: String) -> Data { Data(s.utf8) }

    @Test func startPostsTheEmailAndDevice() throws {
        let request = try #require(HiKlickeyAuthSession.startRequest(backendBaseURL: "https://api.example", email: "gran@example.com", device: device))
        #expect(request.url?.absoluteString == "https://api.example/auth/start")
        #expect(request.httpMethod == "POST")
        let body = try JSONSerialization.jsonObject(with: try #require(request.httpBody)) as? [String: String]
        #expect(body == ["email": "gran@example.com", "device": device])
    }

    @Test func eachAnswerBecomesOneOutcome() {
        let signedIn = HiKlickeyAuthSession.outcome(status: 200, body: json(#"{"status":"signed_in","session":{"access_token":"a","refresh_token":"r","expires_in":3600},"confirmed":false}"#), email: "g@x.co")
        #expect(signedIn == .signedIn(.init(access_token: "a", refresh_token: "r", expires_in: 3600), confirmed: false))
        #expect(HiKlickeyAuthSession.outcome(status: 200, body: json(#"{"status":"code_sent"}"#), email: "g@x.co") == .codeSent)
        #expect(HiKlickeyAuthSession.outcome(status: 402, body: json(#"{"error":"accounts_full"}"#), email: "g@x.co") == .failed(AccountLimitError.accountsFull.message))
        #expect(HiKlickeyAuthSession.outcome(status: 402, body: json(#"{"error":"device_limit"}"#), email: "g@x.co") == .failed(AccountLimitError.deviceLimit.message))
        #expect(HiKlickeyAuthSession.outcome(status: 400, body: json(#"{"error":"bad_email"}"#), email: "g") == .failed("that doesn't look like an email address."))
        #expect(HiKlickeyAuthSession.outcome(status: 401, body: json(#"{"error":"bad_code"}"#), email: "g@x.co") == .failed("that code didn't work. check it, or ask for a new one."))
        #expect(HiKlickeyAuthSession.outcome(status: 429, body: json(#"{"error":"slow_down"}"#), email: "g@x.co") == .failed("too many tries, wait a few minutes and try again."))
        #expect(HiKlickeyAuthSession.outcome(status: 502, body: json("{}"), email: "g@x.co") == .failed("couldn't reach HiKlickey right now, try again in a minute."))
        #expect(HiKlickeyAuthSession.outcome(status: 200, body: json("not json"), email: "g@x.co") == .failed("couldn't reach HiKlickey right now, try again in a minute."))
    }

    @Test func codeAndResendRequests() throws {
        let code = try #require(HiKlickeyAuthSession.codeRequest(backendBaseURL: "https://api.example", email: "g@x.co", code: "123456", device: device))
        #expect(code.url?.path == "/auth/code")
        // F-42: the code sign-in carries the same device hash as /auth/start.
        #expect((try JSONSerialization.jsonObject(with: try #require(code.httpBody)) as? [String: String]) == ["email": "g@x.co", "code": "123456", "device": device])
        let resend = try #require(HiKlickeyAuthSession.resendRequest(backendBaseURL: "https://api.example", token: "tok"))
        #expect(resend.url?.path == "/auth/resend")
        #expect(resend.value(forHTTPHeaderField: "Authorization") == "Bearer tok")
    }

    // MARK: F-42 (Mac half): confirming a guest's email with the code

    @Test func confirmPostsTheCodeWithTheGuestsToken() throws {
        let confirm = try #require(HiKlickeyAuthSession.confirmRequest(backendBaseURL: "https://api.example", token: "guest", code: "123456"))
        #expect(confirm.url?.path == "/auth/confirm")
        #expect(confirm.httpMethod == "POST")
        #expect(confirm.value(forHTTPHeaderField: "Authorization") == "Bearer guest")
        #expect((try JSONSerialization.jsonObject(with: try #require(confirm.httpBody)) as? [String: String]) == ["code": "123456"])
    }

    @Test func eachConfirmAnswerBecomesOneOutcome() {
        let signedIn = HiKlickeyAuthSession.confirmOutcome(status: 200, body: json(#"{"status":"signed_in","session":{"access_token":"a2","refresh_token":"r2","expires_in":3600},"confirmed":true}"#))
        #expect(signedIn == .signedIn(.init(access_token: "a2", refresh_token: "r2", expires_in: 3600)))
        #expect(HiKlickeyAuthSession.confirmOutcome(status: 200, body: json(#"{"status":"already_confirmed"}"#)) == .alreadyConfirmed)
        #expect(HiKlickeyAuthSession.confirmOutcome(status: 401, body: json(#"{"error":"bad_code"}"#)) == .failed(HiKlickeyAuthSession.badCodeMessage))
        // An older backend has no /auth/confirm: the link stays the way.
        #expect(HiKlickeyAuthSession.confirmOutcome(status: 404, body: json("Not Found")) == .notSupported)
        #expect(HiKlickeyAuthSession.confirmOutcome(status: 503, body: json(#"{"error":"accounts_unavailable"}"#)) == .failed(HiKlickeyAuthSession.accountsUnavailableMessage))
    }

    @Test func accountTroubleIsNotAConnectionProblem() {
        #expect(HiKlickeyAuthSession.outcome(status: 503, body: json(#"{"error":"accounts_unavailable"}"#), email: "g@x.co")
                == .failed("HiKlickey's accounts are having trouble right now, try again in a few minutes."))
    }

    @Test func aRetryAfterSaysHowLongToWait() {
        #expect(HiKlickeyAuthSession.outcome(status: 429, body: json(#"{"error":"slow_down"}"#), email: "g@x.co", retryAfterSeconds: 180)
                == .failed("too many tries, wait about 3 minutes and try again."))
        #expect(HiKlickeyAuthSession.slowDownMessage(retryAfterSeconds: 30) == "too many tries, wait about 1 minute and try again.")
        #expect(HiKlickeyAuthSession.slowDownMessage(retryAfterSeconds: 61) == "too many tries, wait about 2 minutes and try again.")
        #expect(HiKlickeyAuthSession.slowDownMessage(retryAfterSeconds: nil) == "too many tries, wait a few minutes and try again.")
        let response = HTTPURLResponse(url: URL(string: "https://api.example")!, statusCode: 429, httpVersion: nil, headerFields: ["Retry-After": "120"])
        #expect(HiKlickeyAuthSession.retryAfterSeconds(of: response) == 120)
        #expect(HiKlickeyAuthSession.retryAfterSeconds(of: nil) == nil)
    }

    @Test func onlyASendInFlightBlocksANewStart() {
        #expect(!HiKlickeyAuthSession.canStart(from: .sending))
        #expect(!HiKlickeyAuthSession.canStart(from: .checkingCode(email: "g@x.co")))
        #expect(HiKlickeyAuthSession.canStart(from: .idle))
        #expect(HiKlickeyAuthSession.canStart(from: .needsCode(email: "g@x.co")))
        #expect(HiKlickeyAuthSession.canStart(from: .failed("no")))
    }

    @Test func aLateReplyNeverUndoesAResetOrSignOut() {
        #expect(HiKlickeyAuthSession.shouldApply(current: .checkingCode(email: "g@x.co"), inFlight: .checkingCode(email: "g@x.co")))
        #expect(HiKlickeyAuthSession.shouldApply(current: .sending, inFlight: .sending))
        #expect(!HiKlickeyAuthSession.shouldApply(current: .idle, inFlight: .checkingCode(email: "g@x.co")))
        #expect(!HiKlickeyAuthSession.shouldApply(current: .idle, inFlight: .sending))
    }

    @Test func aCancelledStartReturnsToIdle() {
        #expect(HiKlickeyAuthSession.isCancellation(CancellationError()))
        #expect(HiKlickeyAuthSession.stateAfterCancellation(.sending) == .idle)
        #expect(HiKlickeyAuthSession.stateAfterCancellation(.checkingCode(email: "g@x.co")) == .needsCode(email: "g@x.co"))
        #expect(HiKlickeyAuthSession.stateAfterCancellation(.needsCode(email: "g@x.co")) == .needsCode(email: "g@x.co"))
    }

    @Test func aRefreshWithAnEmptyEmailKeepsTheStoredOne() throws {
        let reply = { (email: String) in try JSONDecoder().decode(HiKlickeyAuthSession.TokenResponse.self, from: self.json(#"{"access_token":"a","refresh_token":"r","expires_in":3600,"user":{"email":"\#(email)","is_anonymous":true}}"#)) }
        #expect(HiKlickeyAuthSession.refreshedEmail(try reply(""), stored: "gran@example.com") == "gran@example.com")
        #expect(HiKlickeyAuthSession.refreshedEmail(try reply("  "), stored: "gran@example.com") == "gran@example.com")
        #expect(HiKlickeyAuthSession.refreshedEmail(try reply("new@example.com"), stored: "gran@example.com") == "new@example.com")
        let noUser = try JSONDecoder().decode(HiKlickeyAuthSession.TokenResponse.self, from: json(#"{"access_token":"a","refresh_token":"r","expires_in":3600}"#))
        #expect(HiKlickeyAuthSession.refreshedEmail(noUser, stored: "gran@example.com") == "gran@example.com")
    }
}
