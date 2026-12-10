using Core.UI.Alignment;
namespace GGT.Recovery.States {public static class RestoredUIAlignmentInterfaceCodex {
 static void HorizontalBody(IAlignable self,IAlignable.EHorizontal value){self.Horizontal=value;IAlignable.AlignHorizontal(self.RectTransform,value);self.OnAlignmentChanged(self.Horizontal,self.Vertical);}
 static void VerticalBody(IAlignable self,IAlignable.EVertical value){self.Vertical=value;IAlignable.AlignVertical(self.RectTransform,value);self.OnAlignmentChanged(self.Horizontal,self.Vertical);}
 static void BothBody(IAlignable self,IAlignable.EHorizontal horizontal,IAlignable.EVertical vertical){self.Horizontal=horizontal;self.Vertical=vertical;var rect=self.RectTransform;IAlignable.AlignHorizontal(rect,horizontal);IAlignable.AlignVertical(rect,vertical);self.OnAlignmentChanged(self.Horizontal,self.Vertical);}
 [Restores("Core.UI.Alignment.IAlignable","AlignHorizontal",IsStatic=false)]public static void InstanceHorizontal(IAlignable self,IAlignable.EHorizontal a_alignment)=>HorizontalBody(self,a_alignment);
 [Restores("Core.UI.Alignment.IAlignable","AlignVertical",IsStatic=false)]public static void InstanceVertical(IAlignable self,IAlignable.EVertical a_alignment)=>VerticalBody(self,a_alignment);
 [Restores("Core.UI.Alignment.IAlignable","Align",IsStatic=false)]public static void InstanceBoth(IAlignable self,IAlignable.EHorizontal a_horiz,IAlignable.EVertical a_vert)=>BothBody(self,a_horiz,a_vert);
 [Restores("Core.UI.Alignment.IAlignable","AlignHorizontal",IsStatic=true)]public static void StaticHorizontal(IAlignable a_alignable,IAlignable.EHorizontal a_alignment)=>HorizontalBody(a_alignable,a_alignment);
 [Restores("Core.UI.Alignment.IAlignable","AlignVertical",IsStatic=true)]public static void StaticVertical(IAlignable a_alignable,IAlignable.EVertical a_alignment)=>VerticalBody(a_alignable,a_alignment);
 [Restores("Core.UI.Alignment.IAlignable","Align",IsStatic=true)]public static void StaticBoth(IAlignable a_alignable,IAlignable.EHorizontal a_horiz,IAlignable.EVertical a_vert)=>BothBody(a_alignable,a_horiz,a_vert);
}}
