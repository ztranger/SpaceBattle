using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using SpaceBattle.Game.UI;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    /// <summary>
    /// The editor borrows missing letters from system fonts, WebGL can't: there they are
    /// simply not drawn. So the shipped fonts themselves must have every character we use.
    /// </summary>
    public class UiFontTests
    {
        const string UsedInCode = "0123456789+-%/.,:()‹›·×—";

        [Test]
        public void ShippedFontsHaveEveryCharacterOfTheUi([Values(false, true)] bool bold)
        {
            var used = new HashSet<char>(UsedInCode);
            string before = Loc.Language;
            foreach (string language in new[] { "en", "ru" })
            {
                Loc.SetLanguage(language);
                foreach (string key in Loc.Keys(language)) used.UnionWith(Loc.Tr(key));
            }
            Loc.SetLanguage(before);
            for (char c = ' '; c < '\u0500'; c++)
                if (PlayerName.Allows(c)) used.Add(c);
            used.RemoveWhere(char.IsControl);

            var font = bold ? UiFactory.Bold : UiFactory.Regular;
            Assert.IsTrue(font != null);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(font));
            string missing = "";
            foreach (char c in used)
                if (!FontEngine.TryGetGlyphIndex(c, out uint glyph) || glyph == 0) missing += c;
            Assert.AreEqual("", missing);
        }
    }
}
