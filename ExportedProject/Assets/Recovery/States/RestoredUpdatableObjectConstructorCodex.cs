using Core.Managers.Common;
namespace GGT.Recovery.States {public static class RestoredUpdatableObjectConstructorCodex {
 [Restores("Core.Managers.Common.UpdatableObject",".ctor")]
 public static void Construct(UpdatableObject self){self.m_handleGroup=new UpdateControllerHandleGroup();}
}}
