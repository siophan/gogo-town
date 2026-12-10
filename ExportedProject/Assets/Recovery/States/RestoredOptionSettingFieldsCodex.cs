// Native option-setting covariance: exact mov pointer, ret; native field offsets and runtime identity verified.
namespace GGT.Recovery.States {
 public static class RestoredOptionSettingFieldsCodex {
  // mov rax,[rcx+20h]; ret; field Core.Options.ParamTypes.OptionParam_Int/S
  [Restores("Core.Options.ParamTypes.OptionParam_Int/PS","get_ParamSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Int32>.Setting Read00(global::Core.Options.ParamTypes.OptionParam_Int.PS self)=>global::Core.Options.ParamTypes.OptionParam_Int.PS.__f_m_setting(self);
  // mov rax,[rcx+20h]; ret; field Core.Options.ParamTypes.OptionParam_Rebind/S
  [Restores("Core.Options.ParamTypes.OptionParam_Rebind/PS","get_ParamSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.String>.Setting Read01(global::Core.Options.ParamTypes.OptionParam_Rebind.PS self)=>global::Core.Options.ParamTypes.OptionParam_Rebind.PS.__f_m_setting(self);
  // mov rax,[rcx+40h]; ret; field Core.Options.ParamTypes.OptionParam_Int/S
  [Restores("Core.Options.ParamTypes.OptionParam_Int","get_DefaultSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Int32>.Setting Read02(global::Core.Options.ParamTypes.OptionParam_Int self)=>global::Core.Options.ParamTypes.OptionParam_Int.__f_m_defaultSetting(self);
  // mov rax,[rcx+48h]; ret; field Core.Options.ParamTypes.OptionParam_Int/PS[]
  [Restores("Core.Options.ParamTypes.OptionParam_Int","get_PlatformOverrides")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Int32>.PlatformSettings[] Read03(global::Core.Options.ParamTypes.OptionParam_Int self)=>global::Core.Options.ParamTypes.OptionParam_Int.__f_m_platformOverrides(self);
  // mov rax,[rcx+40h]; ret; field Core.Options.ParamTypes.OptionParam_IntLabels/S
  [Restores("Core.Options.ParamTypes.OptionParam_IntLabels","get_DefaultSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Int32>.Setting Read04(global::Core.Options.ParamTypes.OptionParam_IntLabels self)=>global::Core.Options.ParamTypes.OptionParam_IntLabels.__f_m_defaultSetting(self);
  // mov rax,[rcx+48h]; ret; field Core.Options.ParamTypes.OptionParam_IntLabels/PS[]
  [Restores("Core.Options.ParamTypes.OptionParam_IntLabels","get_PlatformOverrides")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Int32>.PlatformSettings[] Read05(global::Core.Options.ParamTypes.OptionParam_IntLabels self)=>global::Core.Options.ParamTypes.OptionParam_IntLabels.__f_m_platformOverrides(self);
  // mov rax,[rcx+40h]; ret; field Core.Options.ParamTypes.OptionParam_RebindControl/S
  [Restores("Core.Options.ParamTypes.OptionParam_RebindControl","get_DefaultSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.String>.Setting Read06(global::Core.Options.ParamTypes.OptionParam_RebindControl self)=>global::Core.Options.ParamTypes.OptionParam_RebindControl.__f_m_defaultSetting(self);
  // mov rax,[rcx+48h]; ret; field Core.Options.ParamTypes.OptionParam_RebindControl/PS[]
  [Restores("Core.Options.ParamTypes.OptionParam_RebindControl","get_PlatformOverrides")]
  public static global::Core.Options.ParamTypes.OptionParam<System.String>.PlatformSettings[] Read07(global::Core.Options.ParamTypes.OptionParam_RebindControl self)=>global::Core.Options.ParamTypes.OptionParam_RebindControl.__f_m_platformOverrides(self);
  // mov rax,[rcx+40h]; ret; field Core.Options.ParamTypes.OptionParam_Rebind/S
  [Restores("Core.Options.ParamTypes.OptionParam_Rebind","get_DefaultSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.String>.Setting Read08(global::Core.Options.ParamTypes.OptionParam_Rebind self)=>global::Core.Options.ParamTypes.OptionParam_Rebind.__f_m_defaultSetting(self);
  // mov rax,[rcx+48h]; ret; field Core.Options.ParamTypes.OptionParam_Rebind/PS[]
  [Restores("Core.Options.ParamTypes.OptionParam_Rebind","get_PlatformOverrides")]
  public static global::Core.Options.ParamTypes.OptionParam<System.String>.PlatformSettings[] Read09(global::Core.Options.ParamTypes.OptionParam_Rebind self)=>global::Core.Options.ParamTypes.OptionParam_Rebind.__f_m_platformOverrides(self);
  // mov rax,[rcx+40h]; ret; field Core.Options.ParamTypes.OptionParam_Bool/S
  [Restores("Core.Options.ParamTypes.OptionParam_Bool","get_DefaultSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Boolean>.Setting Read10(global::Core.Options.ParamTypes.OptionParam_Bool self)=>global::Core.Options.ParamTypes.OptionParam_Bool.__f_m_defaultSetting(self);
  // mov rax,[rcx+48h]; ret; field Core.Options.ParamTypes.OptionParam_Bool/PS[]
  [Restores("Core.Options.ParamTypes.OptionParam_Bool","get_PlatformOverrides")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Boolean>.PlatformSettings[] Read11(global::Core.Options.ParamTypes.OptionParam_Bool self)=>global::Core.Options.ParamTypes.OptionParam_Bool.__f_m_platformOverrides(self);
  // mov rax,[rcx+40h]; ret; field Core.Options.ParamTypes.OptionParam_Float/S
  [Restores("Core.Options.ParamTypes.OptionParam_Float","get_DefaultSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Single>.Setting Read12(global::Core.Options.ParamTypes.OptionParam_Float self)=>global::Core.Options.ParamTypes.OptionParam_Float.__f_m_defaultSetting(self);
  // mov rax,[rcx+48h]; ret; field Core.Options.ParamTypes.OptionParam_Float/PS[]
  [Restores("Core.Options.ParamTypes.OptionParam_Float","get_PlatformOverrides")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Single>.PlatformSettings[] Read13(global::Core.Options.ParamTypes.OptionParam_Float self)=>global::Core.Options.ParamTypes.OptionParam_Float.__f_m_platformOverrides(self);
  // mov rax,[rcx+20h]; ret; field Core.Options.ParamTypes.OptionParam_Bool/S
  [Restores("Core.Options.ParamTypes.OptionParam_Bool/PS","get_ParamSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Boolean>.Setting Read14(global::Core.Options.ParamTypes.OptionParam_Bool.PS self)=>global::Core.Options.ParamTypes.OptionParam_Bool.PS.__f_m_setting(self);
  // mov rax,[rcx+20h]; ret; field Core.Options.ParamTypes.OptionParam_RebindControl/S
  [Restores("Core.Options.ParamTypes.OptionParam_RebindControl/PS","get_ParamSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.String>.Setting Read15(global::Core.Options.ParamTypes.OptionParam_RebindControl.PS self)=>global::Core.Options.ParamTypes.OptionParam_RebindControl.PS.__f_m_setting(self);
  // mov rax,[rcx+20h]; ret; field Core.Options.ParamTypes.OptionParam_Float/S
  [Restores("Core.Options.ParamTypes.OptionParam_Float/PS","get_ParamSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Single>.Setting Read16(global::Core.Options.ParamTypes.OptionParam_Float.PS self)=>global::Core.Options.ParamTypes.OptionParam_Float.PS.__f_m_setting(self);
  // mov rax,[rcx+20h]; ret; field Core.Options.ParamTypes.OptionParam_IntLabels/S
  [Restores("Core.Options.ParamTypes.OptionParam_IntLabels/PS","get_ParamSetting")]
  public static global::Core.Options.ParamTypes.OptionParam<System.Int32>.Setting Read17(global::Core.Options.ParamTypes.OptionParam_IntLabels.PS self)=>global::Core.Options.ParamTypes.OptionParam_IntLabels.PS.__f_m_setting(self);
 }
}
