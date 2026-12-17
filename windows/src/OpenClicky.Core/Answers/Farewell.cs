// Port of macos/HiKlickey/HiKlickey/Farewell.swift
//
// What HiKlickey shows on its way out, typed into the island under a short chime (no voice).
// Every line says how to bring it back, because a tray app with no taskbar button is easy to lose.
// The Mac lines say "⌘ space, type HiKlickey" (Spotlight); on Windows that is the Windows key
// (Start search), so the lines say that instead.

namespace HiKlickey.Core.Answers;

public sealed record Farewell(string Text)
{
    public static IReadOnlyList<Farewell> All { get; } = new[]
    {
        new Farewell("bye for now. windows key, type HiKlickey, and i'm back."),
        new Farewell("off to nap in your start menu. windows key → HiKlickey wakes me."),
        new Farewell("fine, i'll go. you'll miss me by lunch. windows key → HiKlickey"),
        new Farewell("exit, pursued by a bear. windows key, type HiKlickey, and i'm back."),
        new Farewell("it was a pleasure hovering with you. search start for “HiKlickey” to call me back."),
        new Farewell("clocking out. your pointer is all yours. windows key → HiKlickey when you need a hand."),
    };

    public static Farewell Random() => All[System.Random.Shared.Next(All.Count)];
}
