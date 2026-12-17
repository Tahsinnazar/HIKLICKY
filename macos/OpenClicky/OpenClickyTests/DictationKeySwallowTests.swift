//
//  DictationKeySwallowTests.swift
//  HiKlickeyTests
//
//  The active tap's one decision: drop only the recorded key's own key down/up.
//

import CoreGraphics
import Testing
@testable import HiKlickey

struct DictationKeySwallowTests {
    @Test func theRecordedKeyIsSwallowedDownAndUp() {
        #expect(DictationKeySwallow.shouldSwallow(eventType: .keyDown, keyCode: 105, swallowKeyCode: 105, isLiveTyping: false))
        #expect(DictationKeySwallow.shouldSwallow(eventType: .keyUp, keyCode: 105, swallowKeyCode: 105, isLiveTyping: false))
    }

    @Test func everythingElsePasses() {
        #expect(!DictationKeySwallow.shouldSwallow(eventType: .keyDown, keyCode: 0, swallowKeyCode: 105, isLiveTyping: false))
        #expect(!DictationKeySwallow.shouldSwallow(eventType: .flagsChanged, keyCode: 105, swallowKeyCode: 105, isLiveTyping: false))
        #expect(!DictationKeySwallow.shouldSwallow(eventType: .keyDown, keyCode: 105, swallowKeyCode: nil, isLiveTyping: false))
    }

    @Test func HiKlickeysOwnTypingIsNeverSwallowed() {
        #expect(!DictationKeySwallow.shouldSwallow(eventType: .keyDown, keyCode: 105, swallowKeyCode: 105, isLiveTyping: true))
    }
}
