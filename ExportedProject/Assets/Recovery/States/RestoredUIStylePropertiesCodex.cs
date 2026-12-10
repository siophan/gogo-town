using System.Collections.Generic;using Core.UI.Style;
namespace GGT.Recovery.States {public static class RestoredUIStylePropertiesCodex {
 // Restore the public iterator factory as one original method; helper-generated iterator methods are not added to the recovery count.
 [Restores("Core.UI.Style.UIStyleDef","get_Properties")]public static IEnumerable<UIStyleProperty[]> Properties(UIStyleDef self){yield return self.Colours;yield return self.Buttons;yield return self.Floats;yield return self.Labels;}
}}
