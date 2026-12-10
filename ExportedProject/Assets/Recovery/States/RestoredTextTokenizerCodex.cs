using System;using System.Collections.Generic;using System.Text.RegularExpressions;using Core.UI.Tokens;
namespace GGT.Recovery.States {public static class RestoredTextTokenizerCodex {
 const string T="Core.UI.Tokens.TextTokenizer";
 [Restores(T,".cctor")]public static void Init(){TextTokenizer.RawTextRegex=new Regex(@"(?<text>.*?)<",RegexOptions.Singleline);TextTokenizer.PauseRegex=new Regex(@"\G<pause:(?<pauseLength>\w+)>");TextTokenizer.SpeedRegex=new Regex(@"\G<speed:(?<speedValue>\w+)>");TextTokenizer.AnimStartRegex=new Regex(@"\G<anim:(?<animType>\w+)>");TextTokenizer.AnimEndRegex=new Regex(@"\G<\/anim>");TextTokenizer.RichTextRegex=new Regex(@"\G(?:<b>|<\/b>|<i>|<\/i>|<size=.+?>|<\/size>|<color=.+?>|<\/color>|<material=.+?>|<\/material>|<quad material=.+?>)");TextTokenizer.SpriteRegex=new Regex(@"\G<sprite=.+?>");TextTokenizer.KeyStartRegex=new Regex(@"\G<key:(?<keyName>\w+)>");TextTokenizer.KeyEndRegex=new Regex(@"\G<\/key>");}
 [Restores(T,"Tokenize")]public static ICollection<Token> Tokenize(TextTokenizer self,string text){if(text==null)throw new ArgumentNullException("text");var tokens=new List<Token>();if(text==string.Empty)return tokens;int position=0;bool inTag=false;while(position<text.Length){if(!inTag){var raw=TextTokenizer.RawTextRegex.Match(text,position);if(!raw.Success){tokens.Add(new Token(TokenType.RawText,text.Substring(position,text.Length-position)));break;}string value=raw.Groups["text"].Value;if(value!=string.Empty)tokens.Add(new Token(TokenType.RawText,value));position+=value.Length;inTag=true;continue;}
 Match match;string tag=null,group=null;TokenType type=0;
 if((match=TextTokenizer.PauseRegex.Match(text,position)).Success){tag="pause:";group="pauseLength";type=TokenType.PauseTag;}
 else if((match=TextTokenizer.SpeedRegex.Match(text,position)).Success){tag="speed:";group="speedValue";type=TokenType.SpeedChangeTag;}
 else if((match=TextTokenizer.AnimStartRegex.Match(text,position)).Success){tag="anim:";group="animType";type=TokenType.AnimStartTag;}
 else if((match=TextTokenizer.AnimEndRegex.Match(text,position)).Success)type=TokenType.AnimEndTag;
 else if((match=TextTokenizer.SpriteRegex.Match(text,position)).Success)type=TokenType.SpriteInstruction;
 else if((match=TextTokenizer.RichTextRegex.Match(text,position)).Success)type=TokenType.RichTextInstruction;
 else if((match=TextTokenizer.KeyStartRegex.Match(text,position)).Success){tag="key:";group="keyName";type=TokenType.KeyStartTag;}
 else if((match=TextTokenizer.KeyEndRegex.Match(text,position)).Success)type=TokenType.KeyEndTag;
 else{tokens.Add(new Token(TokenType.RawText,"<"));position++;inTag=false;continue;}
 if(tag!=null){var value=match.Groups[group].Value;tokens.Add(new Token(TokenType.OpeningTag,"<"));tokens.Add(new Token(type,tag));tokens.Add(new Token(TokenType.Value,value));tokens.Add(new Token(TokenType.ClosingTag,">"));position+=1+tag.Length+value.Length+1;}else{tokens.Add(new Token(type,match.Value));position+=match.Value.Length;}inTag=false;
 }return tokens;}
}}
