using System;
using Core.UI.Anims;
using Core.UI.Parsing;
using Core.UI.Tokens;

namespace GGT.Recovery.States
{
    // Native field-only nodes preserve raw values; Token and TextNode reject null.
    // EndCharEffectNode's original constructor is empty and deliberately excluded.
    public static class RestoredTextParsingLeavesCodex
    {
        [Restores("Core.UI.Tokens.Token", ".ctor")]
        public static void TokenInit(Token self, TokenType type, string value)
        {
            Token.__bf_Type(self) = type;
            if (value == null) throw new ArgumentNullException("value");
            Token.__bf_Value(self) = value;
        }

        [Restores("Core.UI.Tokens.Token", "ToString")]
        public static string TokenString(Token self) => string.Format("{0}'{1}'", self.Type, self.Value);

        [Restores("Core.UI.Parsing.BeginCharEffectNode", ".ctor")]
        public static void Begin(BeginCharEffectNode self, CharEffect effect) => BeginCharEffectNode.__bf_CharEffect(self) = effect;

        [Restores("Core.UI.Parsing.PauseNode", ".ctor")]
        public static void Pause(PauseNode self, float duration) => PauseNode.__bf_PauseDuration(self) = duration;

        [Restores("Core.UI.Parsing.RichTextInstructionNode", ".ctor")]
        public static void Rich(RichTextInstructionNode self, string value) => RichTextInstructionNode.__bf_Value(self) = value;

        [Restores("Core.UI.Parsing.SpeedChangeNode", ".ctor")]
        public static void Speed(SpeedChangeNode self, float speed) => SpeedChangeNode.__bf_Speed(self) = speed;

        [Restores("Core.UI.Parsing.SpriteNode", ".ctor")]
        public static void Sprite(SpriteNode self, string value) => SpriteNode.__bf_Value(self) = value;

        [Restores("Core.UI.Parsing.TextNode", ".ctor")]
        public static void Text(TextNode self, string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            TextNode.__bf_Text(self) = text;
        }

        [Restores("Core.UI.Anims.CaretEffect", ".ctor")]
        public static void Caret(CaretEffect self, float delay, float speed)
        {
            CaretEffect.__bf_Delay(self) = delay;
            CaretEffect.__bf_Speed(self) = speed;
        }
    }
}
