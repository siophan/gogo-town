using System.Collections.Generic;
using UnityEngine;

namespace Animancer;

[AddComponentMenu("Animancer/Sprite Renderer Texture Swap")]
[HelpURL("https://kybernetik.com.au/animancer/api/Animancer/SpriteRendererTextureSwap")]
[DefaultExecutionOrder(30000)]
public class SpriteRendererTextureSwap : MonoBehaviour
{
	public const int DefaultExecutionOrder = 30000;

	[SerializeField]
	[Tooltip("The SpriteRenderer that will have its Sprite modified")]
	private SpriteRenderer _Renderer;

	[SerializeField]
	[Tooltip("The replacement for the original Sprite texture")]
	private Texture2D _Texture;

	private Dictionary<Sprite, Sprite> _SpriteMap;

	private static readonly Dictionary<Texture2D, Dictionary<Sprite, Sprite>> TextureToSpriteMap;

	public ref SpriteRenderer Renderer
	{
		get
		{
			throw null;
		}
	}

	public Texture2D Texture
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	private void RefreshSpriteMap()
	{
	}

	protected virtual void Awake()
	{
	}

	protected virtual void OnValidate()
	{
	}

	protected virtual void LateUpdate()
	{
	}

	public void ClearCache()
	{
	}

	public static Dictionary<Sprite, Sprite> GetSpriteMap(Texture2D texture)
	{
		return null;
	}

	public static bool TrySwapTexture(Dictionary<Sprite, Sprite> spriteMap, Texture2D texture, ref Sprite sprite)
	{
		return false;
	}

	public static void DestroySprites(Dictionary<Sprite, Sprite> spriteMap)
	{
	}

	public static void DestroySprites(Texture2D texture)
	{
	}
}
