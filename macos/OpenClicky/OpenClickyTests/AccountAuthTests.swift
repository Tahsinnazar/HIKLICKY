import Foundation
import Testing
@testable import HiKlickey

struct AccountAuthTests {
    let config = HiKlickeyAuthSession.AuthConfig(supabaseUrl: "https://db.example", publishableKey: "pk", accountsOpen: true, confirmRedirectUrl: "https://api.example/auth/confirmed")

    @Test func oldBackendsWithoutTheFieldDecode() throws {
        let decoded = try JSONDecoder().decode(HiKlickeyAuthSession.AuthConfig.self, from: Data(#"{"supabaseUrl":"u","publishableKey":"k"}"#.utf8))
        #expect(decoded.accountsOpen == nil)
        #expect(decoded.confirmRedirectUrl == nil)
    }

    @Test func aQuestionNothingCanAnswerStartsAGuestFirst() {
        let nothingCanAnswer = ProviderRoute.unavailable(ProviderRouter.needsAnthropicKeySentence)
        #expect(HiKlickeyAuthSession.shouldStartGuestBeforeAsking(answerRoute: nothingCanAnswer, hasAccountToken: false))
        // Signed in already (a guest whose route went away is refused by the backend, not replaced).
        #expect(!HiKlickeyAuthSession.shouldStartGuestBeforeAsking(answerRoute: nothingCanAnswer, hasAccountToken: true))
    }

    @Test func aKeyOrAPlanNeverGetsAGuest() {
        for route in [ProviderRoute.anthropicDirect, .answerProvider(.claudeCodePlan), .answerProvider(.openAI), .backend] {
            #expect(!HiKlickeyAuthSession.shouldStartGuestBeforeAsking(answerRoute: route, hasAccountToken: false))
        }
    }
}
