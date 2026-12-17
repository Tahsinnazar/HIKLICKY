import Foundation
import Testing
@testable import HiKlickey

struct SignInExpiryTests {
    @Test func aRefusedRefreshTokenEndsTheSession() {
        // 400 is what Supabase answers for an unknown or revoked refresh token (e.g. one issued by
        // the project before the move to US East).
        #expect(HiKlickeyAuthSession.refreshRejectionEndsSession(status: 400))
        #expect(HiKlickeyAuthSession.refreshRejectionEndsSession(status: 401))
        #expect(HiKlickeyAuthSession.refreshRejectionEndsSession(status: 403))
    }

    @Test func aPassingFailureKeepsTheSession() {
        #expect(!HiKlickeyAuthSession.refreshRejectionEndsSession(status: 0))
        #expect(!HiKlickeyAuthSession.refreshRejectionEndsSession(status: 429))
        #expect(!HiKlickeyAuthSession.refreshRejectionEndsSession(status: 500))
        #expect(!HiKlickeyAuthSession.refreshRejectionEndsSession(status: 503))
    }

    @MainActor @Test func aRefusedTokenIsASignInProblemNotABackendFailure() {
        let refused = BackendHTTPError(service: .answers, status: 401, body: Data(#"{"error":"unauthorized"}"#.utf8))
        #expect(CompanionManager.isSignInRejection(refused))
        #expect(!CompanionManager.isAccountNotice(refused))
        #expect(!CompanionManager.isSignInRejection(BackendHTTPError(service: .answers, status: 402, body: Data())))
        #expect(!CompanionManager.isSignInRejection(BackendHTTPError(service: .answers, status: 500, body: Data())))
        // The voice's own 401 is not the question's.
        #expect(!CompanionManager.isSignInRejection(BackendHTTPError(service: .voice, status: 401, body: Data())))
    }

    // BackendSignIn renews a refused token and asks again before the ask lane hears of it; what it
    // throws after that is said with the same sentences the ask lane used when it renewed itself.
    @Test func aSignInOneRenewalCouldNotSaveIsSaidAsBefore() {
        #expect(HiKlickeyAuthSession.spokenSentence(after: BackendSignInError.expired)
                == HiKlickeyAuthSession.spokenSentence(after: .signedOut))
        #expect(HiKlickeyAuthSession.spokenSentence(after: BackendSignInError.expired)
                == "your HiKlickey sign-in has expired. sign in again in settings, account.")
        #expect(HiKlickeyAuthSession.spokenSentence(after: BackendSignInError.couldNotRenew)
                == HiKlickeyAuthSession.unreachableMessage)
    }
}
