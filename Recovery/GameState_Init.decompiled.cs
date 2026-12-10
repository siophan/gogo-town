using System;
using System.Collections;
using System.Collections.Generic;
using Core.Managers;
using Core.Platform;
using Core.Platform.Steam;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.States;

public class GameState_Init : MonoState
{
	private sealed class <LoadScene>d__2(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public GameState_Init <>4__this;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_0014: Expected I4, but got I8
			//IL_008b: Expected I4, but got I8
			//IL_0036: Expected VT, but got I4
			//IL_010d: Expected Obj, but got I4
			GameState_Init gameState_Init = <>4__this;
			if (<>1__state == 0)
			{
				<>1__state = -1;
				AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(gameState_Init.m_sceneName, (LoadSceneParameters)1);
				<>2__current = asyncOperation;
				<>1__state = 1;
				return true;
			}
			if (<>1__state == 1)
			{
				<>1__state = -1;
				Scene sceneByName = SceneManager.GetSceneByName(gameState_Init.m_sceneName);
				Scene scene = default;
				object obj = SceneManager.SetActiveScene_Injected(ref scene);
				((MonoState)gameState_Init).<Parent>k__BackingField.SetState<GameState_Splash>();
			}
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}
	}

	private string m_sceneName;

	protected override void OnEnterState(IState a_fromState)
	{
		PlatformController instance = Singleton<PlatformController>.Instance;
		SteamPlatform platform = new SteamPlatform();
		instance.m_platform = platform;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		}
		<LoadScene>d__2 obj2 = null;
		obj2.<>1__state = 0;
		obj2.<>4__this = this;
		Coroutine coroutine = StartCoroutine(obj2);
	}

	private IEnumerator LoadScene()
	{
		<LoadScene>d__2 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	public GameState_Init()
	{
		//IL_0015: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
