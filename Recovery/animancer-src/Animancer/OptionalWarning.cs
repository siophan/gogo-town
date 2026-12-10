using System;

namespace Animancer;

[Flags]
public enum OptionalWarning
{
	ProOnly = 1,
	CreateGraphWhileDisabled = 2,
	CreateGraphDuringGuiEvent = 4,
	NativeControllerHumanoid = 8,
	NativeControllerHybrid = 0x10,
	DuplicateEvent = 0x20,
	EndEventInterrupt = 0x40,
	UselessEvent = 0x80,
	LockedEvents = 0x100,
	UnsupportedEvents = 0x200,
	UnsupportedSpeed = 0x400,
	UnsupportedIK = 0x800,
	MixerMinChildren = 0x1000,
	MixerSynchronizeZeroLength = 0x2000,
	CustomFadeBounds = 0x4000,
	CustomFadeNotNull = 0x8000,
	AnimatorSpeed = 0x10000,
	UnusedNode = 0x20000,
	PlayableAssetAnimatorBinding = 0x40000,
	MaxStateDepth = 0x80000,
	All = -1
}
