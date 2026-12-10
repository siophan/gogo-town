using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Audio;
using Core.Collectables;
using Core.Common;
using Core.GameData.Data;
using Core.Grids.Pathing;
using Core.Interfaces;
using Core.Localization;
using Core.Produce;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;

namespace Core.Level;

[Token(Token = "0x20009FE")]
public class TerrainType : ScriptableObjectWithGUID, ICollectable, IProduce, IconModule.IIconProvider, IDiscoverable, IDisplayItem
{
	[Token(Token = "0x20009FF")]
	public enum ECategory
	{
		[Token(Token = "0x4002B02")]
		None,
		[Token(Token = "0x4002B03")]
		Water,
		[Token(Token = "0x4002B04")]
		Land,
		[Token(Token = "0x4002B05")]
		Wall,
		[Token(Token = "0x4002B06")]
		Road,
		[Token(Token = "0x4002B07")]
		Void
	}

	[Token(Token = "0x2000A00")]
	public enum SurfaceID
	{
		[Token(Token = "0x4002B09")]
		Generic,
		[Token(Token = "0x4002B0A")]
		Dirt,
		[Token(Token = "0x4002B0B")]
		Stone,
		[Token(Token = "0x4002B0C")]
		Grass,
		[Token(Token = "0x4002B0D")]
		Wood,
		[Token(Token = "0x4002B0E")]
		Sand
	}

	[SerializeField]
	[Token(Token = "0x4002AE3")]
	[FieldOffset(Offset = "0x30")]
	private bool m_appearsInInventory;

	[SerializeField]
	[Token(Token = "0x4002AE4")]
	[FieldOffset(Offset = "0x34")]
	private int m_sortingIndex;

	[SerializeField]
	[Token(Token = "0x4002AE5")]
	[FieldOffset(Offset = "0x38")]
	public float m_heightOffset;

	[SerializeField]
	[Token(Token = "0x4002AE6")]
	[FieldOffset(Offset = "0x40")]
	private TerrainType m_visualSubTypeOf;

	[SerializeField]
	[Token(Token = "0x4002AE7")]
	[FieldOffset(Offset = "0x48")]
	private float m_heightBasis;

	[SerializeField]
	[Token(Token = "0x4002AE8")]
	[FieldOffset(Offset = "0x50")]
	private TileVisGroupSO m_TileVisGroupRef;

	[SerializeField]
	[Token(Token = "0x4002AE9")]
	[FieldOffset(Offset = "0x58")]
	private Color m_debugColour;

	[SerializeField]
	[Token(Token = "0x4002AEA")]
	[FieldOffset(Offset = "0x68")]
	private bool m_isWater;

	[SerializeField]
	[Token(Token = "0x4002AEB")]
	[FieldOffset(Offset = "0x6C")]
	private ECategory m_category;

	[SerializeField]
	[Token(Token = "0x4002AEC")]
	[FieldOffset(Offset = "0x70")]
	private bool m_canPlaceProps;

	[SerializeField]
	[Token(Token = "0x4002AED")]
	[FieldOffset(Offset = "0x71")]
	private bool m_expandUnderNeighbourTiles;

	[SerializeField]
	[Token(Token = "0x4002AEE")]
	[FieldOffset(Offset = "0x74")]
	private PathFilter m_allowedPathingAgents;

	[Header("Collision and pathing")]
	[SerializeField]
	[Token(Token = "0x4002AEF")]
	[FieldOffset(Offset = "0x78")]
	private bool m_NPCCanIdle;

	[SerializeField]
	[Token(Token = "0x4002AF0")]
	[FieldOffset(Offset = "0x7C")]
	private int m_walkCost;

	[SerializeField]
	[Token(Token = "0x4002AF1")]
	[FieldOffset(Offset = "0x80")]
	private int m_walkCostRandomRange;

	[SerializeField]
	[Token(Token = "0x4002AF2")]
	[FieldOffset(Offset = "0x84")]
	private bool m_isSolidCollision;

	[Header("Surface definition")]
	[SerializeField]
	[Token(Token = "0x4002AF3")]
	[FieldOffset(Offset = "0x88")]
	private SurfaceID m_surfaceType;

	[Header("LX Radiosity values")]
	[SerializeField]
	[ColorUsage(false, true)]
	[Token(Token = "0x4002AF4")]
	[FieldOffset(Offset = "0x8C")]
	private Color m_colorLX;

	[SerializeField]
	[Token(Token = "0x4002AF5")]
	[FieldOffset(Offset = "0x9C")]
	private Vector3 m_colorLX_V3;

	[Header("Ambience contribution")]
	[SerializeField]
	[Token(Token = "0x4002AF6")]
	[FieldOffset(Offset = "0xA8")]
	private SoundData_Ambience m_ambienceDay;

	[SerializeField]
	[Token(Token = "0x4002AF7")]
	[FieldOffset(Offset = "0xB0")]
	private SoundData_Ambience m_ambienceNight;

	[Header("Placeable")]
	[Token(Token = "0x4002AF8")]
	[FieldOffset(Offset = "0xB8")]
	public AssetReferenceSprite UISprite;

	[Token(Token = "0x4002AF9")]
	[FieldOffset(Offset = "0xC0")]
	public LocalizedString DisplayName;

	[Token(Token = "0x4002AFA")]
	[FieldOffset(Offset = "0xD8")]
	public LocalizedString DisplayDescription;

	[Header("Maintenance")]
	[Token(Token = "0x4002AFB")]
	[FieldOffset(Offset = "0xF0")]
	public bool CanDamage;

	[Header("Vehicle Mod")]
	[Token(Token = "0x4002AFC")]
	[FieldOffset(Offset = "0xF4")]
	public OverrideValue<float> VehicleSpeedMod;

	[Header("Placement Costs")]
	[SerializeField]
	[FormerlySerializedAs("PlacementCost")]
	[Token(Token = "0x4002AFD")]
	[FieldOffset(Offset = "0xFC")]
	private int m_placementCost;

	[Header("Vehicle Hit")]
	[Token(Token = "0x4002AFE")]
	[FieldOffset(Offset = "0x100")]
	public bool IgnoreHitIfStandingOn;

	[Header("Treasure")]
	[Token(Token = "0x4002AFF")]
	[FieldOffset(Offset = "0x101")]
	public bool IsTreasureSpawn;

	[SerializeField]
	[UIDCollectionRef(typeof(ActorCategoryCollection_Terrain), false)]
	[Token(Token = "0x4002B00")]
	[FieldOffset(Offset = "0x108")]
	public UIDCollectionBase<ActorCategoryCollection_Terrain.Data>.Ref TerrainCategory;

	[Token(Token = "0x170008C4")]
	public int SortingIndex
	{
		[Token(Token = "0x6003ED9")]
		[Address(RVA = "0x5D02B0", Offset = "0x5CF0B0", Length = "0x4")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x170008C5")]
	public float HeightSortOffset
	{
		[Token(Token = "0x6003EDA")]
		[Address(RVA = "0x9BCC30", Offset = "0x9BBA30", Length = "0x6")]
		get
		{
			return 0f;
		}
	}

	[Token(Token = "0x170008C6")]
	public bool ExpandUnderNeighbour
	{
		[Token(Token = "0x6003EDB")]
		[Address(RVA = "0x9BCC40", Offset = "0x9BBA40", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008C7")]
	public TerrainType SubTypeComp
	{
		[Token(Token = "0x6003EDC")]
		[Address(RVA = "0x9BCC50", Offset = "0x9BBA50", Length = "0xDC")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008C8")]
	public Color DebugColour
	{
		[Token(Token = "0x6003EDD")]
		[Address(RVA = "0x9BCD30", Offset = "0x9BBB30", Length = "0xB")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x170008C9")]
	public bool AppearsInInventory
	{
		[Token(Token = "0x6003EDE")]
		[Address(RVA = "0x8565D0", Offset = "0x8553D0", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008CA")]
	public Vector3 LXColorV3
	{
		[Token(Token = "0x6003EDF")]
		[Address(RVA = "0x9BCD40", Offset = "0x9BBB40", Length = "0x19")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x170008CB")]
	public SoundData_Ambience AmbientSoundDay
	{
		[Token(Token = "0x6003EE0")]
		[Address(RVA = "0x5885D0", Offset = "0x5873D0", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008CC")]
	public SoundData_Ambience AmbientSoundNight
	{
		[Token(Token = "0x6003EE1")]
		[Address(RVA = "0x68E300", Offset = "0x68D100", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008CD")]
	public SurfaceID SurfaceType
	{
		[Token(Token = "0x6003EE2")]
		[Address(RVA = "0x7CB310", Offset = "0x7CA110", Length = "0x7")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x170008CE")]
	public bool IsSolidCollision
	{
		[Token(Token = "0x6003EE3")]
		[Address(RVA = "0x9BCD60", Offset = "0x9BBB60", Length = "0x8")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008CF")]
	public bool IsWater
	{
		[Token(Token = "0x6003EE4")]
		[Address(RVA = "0x9BCD70", Offset = "0x9BBB70", Length = "0x8")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008D0")]
	public bool NoTerraformUnderActors
	{
		[Token(Token = "0x6003EE5")]
		[Address(RVA = "0x9BCD80", Offset = "0x9BBB80", Length = "0x12")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008D1")]
	public ECategory Category
	{
		[Token(Token = "0x6003EE6")]
		[Address(RVA = "0x875FB0", Offset = "0x874DB0", Length = "0x4")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x170008D2")]
	public float FloorHeight
	{
		[Token(Token = "0x6003EE7")]
		[Address(RVA = "0x9BCDA0", Offset = "0x9BBBA0", Length = "0x6")]
		get
		{
			return 0f;
		}
	}

	[Token(Token = "0x170008D3")]
	public bool CanNPCIdle
	{
		[Token(Token = "0x6003EE8")]
		[Address(RVA = "0x5ACD50", Offset = "0x5ABB50", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008D4")]
	public PathFilter AllowedPathingAgents
	{
		[Token(Token = "0x6003EE9")]
		[Address(RVA = "0x9BCDB0", Offset = "0x9BBBB0", Length = "0x4")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x170008D5")]
	public int PlacementCost
	{
		[Token(Token = "0x6003EEA")]
		[Address(RVA = "0x9BCDC0", Offset = "0x9BBBC0", Length = "0x28")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x170008D6")]
	public int WalkCost
	{
		[Token(Token = "0x6003EED")]
		[Address(RVA = "0x9BCF70", Offset = "0x9BBD70", Length = "0x4")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x170008D7")]
	public int WalkCostRandomRange
	{
		[Token(Token = "0x6003EEE")]
		[Address(RVA = "0x9BCF80", Offset = "0x9BBD80", Length = "0x7")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x170008D8")]
	public bool CanPlaceProps
	{
		[Token(Token = "0x6003EEF")]
		[Address(RVA = "0x9BCF90", Offset = "0x9BBD90", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008D9")]
	public bool IsHiddenContent
	{
		[Token(Token = "0x6003EF7")]
		[Address(RVA = "0x584300", Offset = "0x583100", Length = "0x3")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008DA")]
	bool IDiscoverable.ShowInCollections
	{
		[Token(Token = "0x6003EF9")]
		[Address(RVA = "0x584300", Offset = "0x583100", Length = "0x3")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008DB")]
	LocalizedString IDisplayItem.DisplayName
	{
		[Token(Token = "0x6003EFC")]
		[Address(RVA = "0x9BD430", Offset = "0x9BC230", Length = "0x1B")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x6003EEB")]
	[Address(RVA = "0x9BCDF0", Offset = "0x9BBBF0", Length = "0x152")]
	public bool CheckSameSubType(TerrainType m_compareTerrain)
	{
		return false;
	}

	[Token(Token = "0x6003EEC")]
	[Address(RVA = "0x9BCF50", Offset = "0x9BBD50", Length = "0x17")]
	public bool IsWalkable(PathFilter agentTypes)
	{
		return false;
	}

	[Token(Token = "0x6003EF0")]
	[Address(RVA = "0x9BCFA0", Offset = "0x9BBDA0", Length = "0x13B")]
	public void GetTilePrefab(int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef, out AssetReferenceGameObject a_prefabOut, out Quaternion a_rotationOut, out Vector2 a_posOffsetOut)
	{
		a_prefabOut = null;
		a_rotationOut = default;
		a_posOffsetOut = default;
	}

	[Token(Token = "0x6003EF1")]
	[Address(RVA = "0x9BD0E0", Offset = "0x9BBEE0", Length = "0x2A")]
	public void ApplyVisualPostOp(GameObject a_tileVisualGO)
	{
	}

	[Token(Token = "0x6003EF2")]
	[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
	protected override void OnBeforeSerializeInternal(bool a_isNewOrDupe)
	{
	}

	[Token(Token = "0x6003EF3")]
	[Address(RVA = "0x9BD110", Offset = "0x9BBF10", Length = "0x1C")]
	public bool RequiresUpdateOnChange(TerrainType a_cellTerrain)
	{
		return false;
	}

	[Token(Token = "0x6003EF4")]
	[Address(RVA = "0x9BD130", Offset = "0x9BBF30", Length = "0x158")]
	public void Collect(int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid)
	{
		a_actualQuantity = default;
		a_uid = default;
	}

	[Token(Token = "0x6003EF5")]
	[Address(RVA = "0x9BD290", Offset = "0x9BC090", Length = "0x59")]
	public bool TryGetSprite(out AssetReferenceSprite a_sprite)
	{
		a_sprite = null;
		return false;
	}

	[Token(Token = "0x6003EF6")]
	[Address(RVA = "0x6FC1A0", Offset = "0x6FAFA0", Length = "0x8")]
	public AssetReferenceSprite GetSpriteRef()
	{
		return null;
	}

	[Token(Token = "0x6003EF8")]
	[Address(RVA = "0x9BD2F0", Offset = "0x9BC0F0", Length = "0x130")]
	public bool CanProduce()
	{
		return false;
	}

	[Token(Token = "0x6003EFA")]
	[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
	void IDiscoverable.OnDiscovered(int a_discoveredBy)
	{
	}

	[Token(Token = "0x6003EFB")]
	[Address(RVA = "0x9BD430", Offset = "0x9BC230", Length = "0x1B")]
	LocalizedString IDiscoverable.GetDisplayName()
	{
		return default;
	}

	[Token(Token = "0x6003EFD")]
	[Address(RVA = "0x5B81D0", Offset = "0x5B6FD0", Length = "0x7")]
	public TerrainType()
	{
	}
}
