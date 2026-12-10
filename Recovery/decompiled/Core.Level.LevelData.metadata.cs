using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Attributes;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Grids.Expandable;
using Core.Level.InitData;
using Core.NPC;
using Core.Recipes;
using Core.Serialization;
using Core.Story;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.Serialization;

namespace Core.Level;

[CreateAssetMenu(menuName = "DWC/Level Data")]
[Token(Token = "0x20009EE")]
public class LevelData : ScriptableObjectWithGUID, IUIDValidator
{
	[Token(Token = "0x20009EF")]
	public struct Level : IChildSerializer, IEquatable<Level>
	{
		[Token(Token = "0x4002AC0")]
		[FieldOffset(Offset = "0x0")]
		public int LevelIndex = 0;

		[Token(Token = "0x170008AE")]
		public bool IsValid
		{
			[Token(Token = "0x6003E9C")]
			[Address(RVA = "0x9BBD40", Offset = "0x9BAB40", Length = "0x7")]
			get
			{
				return false;
			}
		}

		[Token(Token = "0x6003E99")]
		[Address(RVA = "0x9BBA90", Offset = "0x9BA890", Length = "0xD9")]
		public void Serialize(Serializer a_serializer)
		{
		}

		[Token(Token = "0x6003E9A")]
		[Address(RVA = "0x9BBB70", Offset = "0x9BA970", Length = "0x1C9")]
		public void SerializeChild(Serializer a_serializer)
		{
		}

		[Token(Token = "0x6003E9B")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		public void SetDefaultValues()
		{
		}

		[MethodImpl((MethodImplOptions)256)]
		[Token(Token = "0x6003E9D")]
		[Address(RVA = "0x5EBA10", Offset = "0x5EA810", Length = "0x3")]
		public Level(int a_levelIndex)
		{
		}

		[Token(Token = "0x6003E9E")]
		[Address(RVA = "0x5EBAE0", Offset = "0x5EA8E0", Length = "0x3")]
		public static implicit operator int(Level v)
		{
			return 0;
		}

		[Token(Token = "0x6003E9F")]
		[Address(RVA = "0x5EBAE0", Offset = "0x5EA8E0", Length = "0x3")]
		public static implicit operator Level(int v)
		{
			return default;
		}

		[Token(Token = "0x6003EA0")]
		[Address(RVA = "0x9BBD50", Offset = "0x9BAB50", Length = "0x100")]
		public UID GetGUIDSlow()
		{
			return default;
		}

		[Token(Token = "0x6003EA1")]
		[Address(RVA = "0x9BBE60", Offset = "0x9BAC60", Length = "0x4E")]
		public LevelData ResolveLevel()
		{
			return null;
		}

		[Token(Token = "0x6003EA2")]
		[Address(RVA = "0x9BBEB0", Offset = "0x9BACB0", Length = "0x80")]
		public override bool Equals(object a_obj)
		{
			return false;
		}

		[MethodImpl((MethodImplOptions)256)]
		[Token(Token = "0x6003EA3")]
		[Address(RVA = "0x5EB470", Offset = "0x5EA270", Length = "0x3")]
		public override int GetHashCode()
		{
			return 0;
		}

		[Token(Token = "0x6003EA4")]
		[Address(RVA = "0x9BBF40", Offset = "0x9BAD40", Length = "0x105")]
		public string GetLevelName()
		{
			return null;
		}

		[MethodImpl((MethodImplOptions)256)]
		[Token(Token = "0x6003EA5")]
		[Address(RVA = "0x5EBAF0", Offset = "0x5EA8F0", Length = "0x6")]
		public bool Equals(Level other)
		{
			return false;
		}

		[MethodImpl((MethodImplOptions)256)]
		[Token(Token = "0x6003EA6")]
		[Address(RVA = "0x9BC050", Offset = "0x9BAE50", Length = "0x8")]
		public bool Equals(ref Level other)
		{
			return false;
		}

		[Token(Token = "0x6003EA7")]
		[Address(RVA = "0x5EBAD0", Offset = "0x5EA8D0", Length = "0x6")]
		public static bool operator ==(Level a_levelA, Level a_levelB)
		{
			return false;
		}

		[Token(Token = "0x6003EA8")]
		[Address(RVA = "0x9BC060", Offset = "0x9BAE60", Length = "0x6")]
		public static bool operator !=(Level a_levelA, Level a_levelB)
		{
			return false;
		}

		[Token(Token = "0x6003EA9")]
		[Address(RVA = "0x9BC070", Offset = "0x9BAE70", Length = "0x1C6")]
		public string UnsafeToString()
		{
			return null;
		}

		[Token(Token = "0x6003EAA")]
		[Address(RVA = "0x9BC240", Offset = "0x9BB040", Length = "0xD1")]
		public override string ToString()
		{
			return null;
		}
	}

	[Serializable]
	[Token(Token = "0x20009F0")]
	public struct LevelRef : IChildSerializer
	{
		[Token(Token = "0x4002AC1")]
		[FieldOffset(Offset = "0x0")]
		public LevelData LevelData = null;

		[Token(Token = "0x4002AC2")]
		[FieldOffset(Offset = "0x8")]
		public UID StaticTarget = default;

		[Token(Token = "0x170008AF")]
		public bool HasTarget
		{
			[Token(Token = "0x6003EAF")]
			[Address(RVA = "0x9BC580", Offset = "0x9BB380", Length = "0x11A")]
			get
			{
				return false;
			}
		}

		[Token(Token = "0x6003EAB")]
		[Address(RVA = "0x9BC320", Offset = "0x9BB120", Length = "0xD9")]
		public void Serialize(Serializer a_serializer)
		{
		}

		[Token(Token = "0x6003EAC")]
		[Address(RVA = "0x9BC400", Offset = "0x9BB200", Length = "0xCB")]
		public void SerializeChild(Serializer a_serializer)
		{
		}

		[Token(Token = "0x6003EAD")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		public void SetDefaultValues()
		{
		}

		[Token(Token = "0x6003EAE")]
		[Address(RVA = "0x9BC4D0", Offset = "0x9BB2D0", Length = "0xAA")]
		public LevelRef(LevelData a_levelData, UID a_id)
		{
		}
	}

	[Token(Token = "0x20009F1")]
	public abstract class DataElement : IUIDSource
	{
		[Token(Token = "0x170008B0")]
		public abstract UID TypeUID
		{
			[Token(Token = "0x6003EB1")]
			get;
		}

		[Token(Token = "0x170008B1")]
		public abstract UID InstanceUID
		{
			[Token(Token = "0x6003EB2")]
			get;
		}

		[Token(Token = "0x170008B2")]
		public abstract string FriendlyName
		{
			[Token(Token = "0x6003EB3")]
			get;
		}

		[Token(Token = "0x170008B3")]
		public abstract ActorType ActorType
		{
			[Token(Token = "0x6003EB4")]
			get;
		}

		[Token(Token = "0x170008B4")]
		public abstract Color FillColour
		{
			[Token(Token = "0x6003EB5")]
			get;
		}

		[Token(Token = "0x170008B5")]
		public abstract Color BorderColour
		{
			[Token(Token = "0x6003EB6")]
			get;
		}

		[Token(Token = "0x170008B6")]
		public abstract UID ID
		{
			[Token(Token = "0x6003EB7")]
			get;
			[Token(Token = "0x6003EB8")]
			set;
		}

		[Token(Token = "0x6003EB0")]
		[Address(RVA = "0x9BC6A0", Offset = "0x9BB4A0", Length = "0x7D")]
		public Type GetUniqueType()
		{
			return null;
		}

		[Token(Token = "0x6003EB9")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		protected DataElement()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009F2")]
	public abstract class DataElement<T> : DataElement where T : ActorType
	{
		[SerializeField]
		[Token(Token = "0x4002AC3")]
		[FieldOffset(Offset = "0x0")]
		public T Data;

		[SerializeField]
		[Token(Token = "0x4002AC4")]
		[FieldOffset(Offset = "0x0")]
		protected UID m_instanceUID;

		[Token(Token = "0x170008B7")]
		public override UID ID
		{
			[Token(Token = "0x6003EBA")]
			[Address(RVA = "0x59F830", Offset = "0x59E630", Length = "0x5")]
			get
			{
				return default;
			}
			[Token(Token = "0x6003EBB")]
			[Address(RVA = "0x59F840", Offset = "0x59E640", Length = "0x52")]
			set
			{
			}
		}

		[Token(Token = "0x170008B8")]
		public override ActorType ActorType
		{
			[Token(Token = "0x6003EBC")]
			[Address(RVA = "0x5A7CC0", Offset = "0x5A6AC0", Length = "0x5")]
			get
			{
				return null;
			}
		}

		[Token(Token = "0x170008B9")]
		public override UID InstanceUID
		{
			[Token(Token = "0x6003EBD")]
			[Address(RVA = "0x59F830", Offset = "0x59E630", Length = "0x5")]
			get
			{
				return default;
			}
		}

		[Token(Token = "0x170008BA")]
		[field: Token(Token = "0x4002AC5")]
		[field: FieldOffset(Offset = "0x0")]
		public override Color FillColour
		{
			[Token(Token = "0x6003EBE")]
			[Address(RVA = "0x58B030", Offset = "0x589E30", Length = "0xB")]
			get;
		}

		[Token(Token = "0x170008BB")]
		public override Color BorderColour
		{
			[Token(Token = "0x6003EBF")]
			[Address(RVA = "0x239CA20", Offset = "0x239B820", Length = "0x5C")]
			get
			{
				return default;
			}
		}

		[Token(Token = "0x6003EC0")]
		[Address(RVA = "0xFABAC0", Offset = "0xFAA8C0", Length = "0x328")]
		public bool TryGetInitData<TInitData>(LevelData a_data, out TInitData a_initData) where TInitData : LevelInitData
		{
			a_initData = null;
			return false;
		}

		[Token(Token = "0x6003EC1")]
		[Address(RVA = "0x239CA80", Offset = "0x239B880", Length = "0x97")]
		public void GenerateGUID()
		{
		}

		[Token(Token = "0x6003EC2")]
		[Address(RVA = "0x239CB20", Offset = "0x239B920", Length = "0x122")]
		public void Create(LevelData a_level, T a_data)
		{
		}

		[Token(Token = "0x6003EC3")]
		protected abstract void CreateInternal(LevelData a_level);

		[Token(Token = "0x6003EC4")]
		[Address(RVA = "0x239CC50", Offset = "0x239BA50", Length = "0xD")]
		protected DataElement()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009F3")]
	public abstract class GridDataElement<T> : DataElement<T> where T : ActorType
	{
		[SerializeField]
		[Token(Token = "0x4002AC6")]
		[FieldOffset(Offset = "0x0")]
		public ExpandableGrid<bool> Coordinates;

		[Token(Token = "0x6003EC5")]
		[Address(RVA = "0x1772220", Offset = "0x1771020", Length = "0x202")]
		protected GridDataElement()
		{
		}
	}

	[Token(Token = "0x20009F4")]
	public enum EHeading
	{
		[Token(Token = "0x4002AC8")]
		Heading_0 = 0,
		[Token(Token = "0x4002AC9")]
		Heading_90 = 90,
		[Token(Token = "0x4002ACA")]
		Heading_180 = 180,
		[Token(Token = "0x4002ACB")]
		Heading_270 = 270
	}

	[Serializable]
	[Token(Token = "0x20009F5")]
	public class ActorData : DataElement<ActorType>
	{
		[ExposedLevelData]
		[SerializeReference]
		[SubclassSelector]
		[NonReorderable]
		[Token(Token = "0x4002ACC")]
		[FieldOffset(Offset = "0x30")]
		public IActorComponent[] InitialComponentData;

		[Token(Token = "0x4002ACD")]
		[FieldOffset(Offset = "0x38")]
		public Vector2Int Position;

		[Token(Token = "0x4002ACE")]
		[FieldOffset(Offset = "0x40")]
		public EHeading Heading;

		[Token(Token = "0x4002ACF")]
		[FieldOffset(Offset = "0x48")]
		private string m_friendlyName;

		[Token(Token = "0x170008BC")]
		public override UID TypeUID
		{
			[Token(Token = "0x6003EC7")]
			[Address(RVA = "0x9BC7C0", Offset = "0x9BB5C0", Length = "0x1B")]
			get
			{
				return default;
			}
		}

		[Token(Token = "0x170008BD")]
		public override string FriendlyName
		{
			[Token(Token = "0x6003EC8")]
			[Address(RVA = "0x9BC7E0", Offset = "0x9BB5E0", Length = "0xA0")]
			get
			{
				return null;
			}
		}

		[Token(Token = "0x6003EC6")]
		[Address(RVA = "0x9BC720", Offset = "0x9BB520", Length = "0x9D")]
		protected override void CreateInternal(LevelData a_level)
		{
		}

		[Token(Token = "0x6003EC9")]
		[Address(RVA = "0x9BC890", Offset = "0x9BB690", Length = "0x3C")]
		public ActorData()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009F6")]
	public class ZoneData : GridDataElement<ZonedPropActorType>
	{
		[SerializeField]
		[ExposedLevelData]
		[Token(Token = "0x4002AD0")]
		[FieldOffset(Offset = "0x38")]
		private string m_name;

		[Token(Token = "0x170008BE")]
		public override Color FillColour
		{
			[Token(Token = "0x6003ECA")]
			[Address(RVA = "0x9BC8D0", Offset = "0x9BB6D0", Length = "0x65")]
			get
			{
				return default;
			}
		}

		[Token(Token = "0x170008BF")]
		public override UID TypeUID
		{
			[Token(Token = "0x6003ECC")]
			[Address(RVA = "0x9BC7C0", Offset = "0x9BB5C0", Length = "0x1B")]
			get
			{
				return default;
			}
		}

		[Token(Token = "0x170008C0")]
		public override string FriendlyName
		{
			[Token(Token = "0x6003ECD")]
			[Address(RVA = "0x9BC9F0", Offset = "0x9BB7F0", Length = "0xDE")]
			get
			{
				return null;
			}
		}

		[Token(Token = "0x6003ECB")]
		[Address(RVA = "0x9BC940", Offset = "0x9BB740", Length = "0xA0")]
		protected override void CreateInternal(LevelData a_level)
		{
		}

		[Token(Token = "0x6003ECE")]
		[Address(RVA = "0x9BCAD0", Offset = "0x9BB8D0", Length = "0x3E")]
		public ZoneData()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009F7")]
	public class TownieData
	{
		[Token(Token = "0x4002AD1")]
		[FieldOffset(Offset = "0x10")]
		public NPCDefSO Townie;

		[LevelRef(typeof(OwnerModule), null, false)]
		[Token(Token = "0x4002AD2")]
		[FieldOffset(Offset = "0x18")]
		public LevelRef Home;

		[LevelRef(typeof(OwnerModule), null, false)]
		[Token(Token = "0x4002AD3")]
		[FieldOffset(Offset = "0x28")]
		public LevelRef Work;

		[Token(Token = "0x6003ECF")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		public TownieData()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009F8")]
	public class PermissionsData
	{
		[LevelRef(typeof(OwnerModule), null, true)]
		[Token(Token = "0x4002AD4")]
		[FieldOffset(Offset = "0x10")]
		public LevelRef Target;

		[Token(Token = "0x4002AD5")]
		[FieldOffset(Offset = "0x20")]
		public OwnerSlotDef Definition;

		[LevelRef(typeof(PermissionsModule), null, true)]
		[Token(Token = "0x4002AD6")]
		[FieldOffset(Offset = "0x28")]
		public LevelRef InstanceType;

		[Token(Token = "0x6003ED0")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		public PermissionsData()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009F9")]
	public class FitoutData
	{
		[LevelRef(typeof(FitoutModule), null, true)]
		[Token(Token = "0x4002AD7")]
		[FieldOffset(Offset = "0x10")]
		public LevelRef Target;

		[Token(Token = "0x4002AD8")]
		[FieldOffset(Offset = "0x20")]
		public BuildingFitoutActorType Fitout;

		[AssetSelector(typeof(IInventoryItem))]
		[Token(Token = "0x4002AD9")]
		[FieldOffset(Offset = "0x28")]
		public List<ScriptableObjectWithGUID> DefaultInventorySlots;

		[Range(0f, 1f)]
		[Token(Token = "0x4002ADA")]
		[FieldOffset(Offset = "0x30")]
		public float PercentageFull;

		[Token(Token = "0x6003ED1")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		public FitoutData()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009FA")]
	public class StorageData
	{
		[LevelRef(typeof(StorageModule), null, true)]
		[Token(Token = "0x4002ADB")]
		[FieldOffset(Offset = "0x10")]
		public LevelRef Target;

		[Token(Token = "0x4002ADC")]
		[FieldOffset(Offset = "0x20")]
		public List<ItemActorType> Items;

		[Token(Token = "0x4002ADD")]
		[FieldOffset(Offset = "0x28")]
		public List<Recipe> Recipes;

		[Token(Token = "0x6003ED2")]
		[Address(RVA = "0x57E170", Offset = "0x57CF70", Length = "0x3")]
		public StorageData()
		{
		}
	}

	[Serializable]
	[Token(Token = "0x20009FB")]
	public struct ZoneTerrainRules
	{
		[Token(Token = "0x4002ADE")]
		[FieldOffset(Offset = "0x0")]
		public ZonedPropActorType Zone;

		[Token(Token = "0x4002ADF")]
		[FieldOffset(Offset = "0x8")]
		public TerrainTypeRuleset TerrainRules;
	}

	[Token(Token = "0x4002A9D")]
	private const int CELL_SIZE = 1;

	[Token(Token = "0x4002A9E")]
	[FieldOffset(Offset = "0x30")]
	public int LevelIndex;

	[Token(Token = "0x4002A9F")]
	[FieldOffset(Offset = "0x38")]
	public string FriendlyName;

	[Token(Token = "0x4002AA0")]
	[FieldOffset(Offset = "0x40")]
	public ELevelDataCategory LevelCategory;

	[Header("Treasure Spawning")]
	[Token(Token = "0x4002AA1")]
	[FieldOffset(Offset = "0x44")]
	public bool EnableTreasureSpawning;

	[ConditionalHide("EnableTreasureSpawning", new object[] { })]
	[Token(Token = "0x4002AA2")]
	[FieldOffset(Offset = "0x48")]
	public ETreasureBiomeTag BiomeTags;

	[Header("Options")]
	[SerializeField]
	[Token(Token = "0x4002AA3")]
	[FieldOffset(Offset = "0x4C")]
	private bool m_canEdit;

	[SerializeField]
	[Token(Token = "0x4002AA4")]
	[FieldOffset(Offset = "0x4D")]
	private bool m_hasMaintenance;

	[SerializeField]
	[Token(Token = "0x4002AA5")]
	[FieldOffset(Offset = "0x4E")]
	private bool m_hasTourists;

	[SerializeField]
	[Token(Token = "0x4002AA6")]
	[FieldOffset(Offset = "0x50")]
	private OverrideValue<string> m_customBuildCamera;

	[SerializeField]
	[Token(Token = "0x4002AA7")]
	[FieldOffset(Offset = "0x60")]
	private bool m_hasCustomisation;

	[SerializeField]
	[Token(Token = "0x4002AA8")]
	[FieldOffset(Offset = "0x61")]
	private bool m_hasMap;

	[SerializeField]
	[Token(Token = "0x4002AA9")]
	[FieldOffset(Offset = "0x62")]
	private bool m_canHaveWeather;

	[SerializeField]
	[Token(Token = "0x4002AAA")]
	[FieldOffset(Offset = "0x63")]
	private bool m_checkForPests;

	[SerializeField]
	[Token(Token = "0x4002AAB")]
	[FieldOffset(Offset = "0x64")]
	private bool m_canModifyZones;

	[Header("Visual Settings")]
	[SerializeField]
	[Token(Token = "0x4002AAC")]
	[FieldOffset(Offset = "0x65")]
	private bool m_softMapEdge;

	[SerializeField]
	[Token(Token = "0x4002AAD")]
	[FieldOffset(Offset = "0x68")]
	private TerrainType m_defaultTerrain;

	[SerializeField]
	[Token(Token = "0x4002AAE")]
	[FieldOffset(Offset = "0x70")]
	private EnviroDataSO m_enviro;

	[Header("Data")]
	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AAF")]
	[FieldOffset(Offset = "0x78")]
	private List<ActorData> m_actorData;

	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AB0")]
	[FieldOffset(Offset = "0x80")]
	private List<ZoneData> m_zoneData;

	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AB1")]
	[FieldOffset(Offset = "0x88")]
	private List<PermissionsData> m_permissionsData;

	[FormerlySerializedAs("m_townieData")]
	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AB2")]
	[FieldOffset(Offset = "0x90")]
	private List<TownieData> m_townies;

	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AB3")]
	[FieldOffset(Offset = "0x98")]
	private List<FitoutData> m_fitoutData;

	[FormerlySerializedAs("m_storageData")]
	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AB4")]
	[FieldOffset(Offset = "0xA0")]
	private List<StorageData> m_storage;

	[SerializeField]
	[NonReorderable]
	[Token(Token = "0x4002AB5")]
	[FieldOffset(Offset = "0xA8")]
	private List<LevelInitData.Group> m_levelInitData;

	[SerializeField]
	[Token(Token = "0x4002AB6")]
	[FieldOffset(Offset = "0xB0")]
	private ExpandableGrid<TerrainType> m_world;

	[SerializeField]
	[Token(Token = "0x4002AB7")]
	[FieldOffset(Offset = "0xB8")]
	private Core.Story.Story m_triggerStoryOnEnter;

	[SerializeField]
	[Tooltip("On Interior levels, you'll want to set this to -5,-5,-5,-5, to allow the cursor to go 5 pixels further than the normal bounds for dockable placement.")]
	[Token(Token = "0x4002AB8")]
	[FieldOffset(Offset = "0xC0")]
	private RectInt m_buildModeCameraBorderBounds;

	[FormerlySerializedAs("m_terrainRules")]
	[Header("Terrain Rules")]
	[SerializeField]
	[Token(Token = "0x4002AB9")]
	[FieldOffset(Offset = "0xD0")]
	private TerrainTypeRuleset m_defaultTerrainRules;

	[Token(Token = "0x4002ABA")]
	[FieldOffset(Offset = "0xD8")]
	public PropCategoryGroup PropCategoryRules;

	[Token(Token = "0x4002ABB")]
	[FieldOffset(Offset = "0xE0")]
	public bool CanPlacePropsAnywhere;

	[Token(Token = "0x4002ABC")]
	[FieldOffset(Offset = "0xE1")]
	public bool DontEscapeIfTrapped;

	[SerializeField]
	[Token(Token = "0x4002ABD")]
	[FieldOffset(Offset = "0xE8")]
	private ZoneTerrainRules[] m_zoneSpecificRules;

	[Header("Achievements")]
	[Token(Token = "0x4002ABE")]
	[FieldOffset(Offset = "0xF0")]
	public AchievementStatUnlock.ECode LevelAchievementCode;

	[Header("Debug")]
	[Token(Token = "0x4002ABF")]
	[FieldOffset(Offset = "0xF8")]
	public string[] DebugCommandsToRun;

	[Token(Token = "0x17000895")]
	public int CellSize
	{
		[Token(Token = "0x6003E6F")]
		[Address(RVA = "0x5885C0", Offset = "0x5873C0", Length = "0x6")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x17000896")]
	public int Width
	{
		[Token(Token = "0x6003E70")]
		[Address(RVA = "0x9B99D0", Offset = "0x9B87D0", Length = "0x44")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x17000897")]
	public int Height
	{
		[Token(Token = "0x6003E71")]
		[Address(RVA = "0x9B9A20", Offset = "0x9B8820", Length = "0x44")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x17000898")]
	public bool HasMaintenance
	{
		[Token(Token = "0x6003E72")]
		[Address(RVA = "0x9B9A70", Offset = "0x9B8870", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x17000899")]
	public bool HasTourists
	{
		[Token(Token = "0x6003E73")]
		[Address(RVA = "0x9B9A80", Offset = "0x9B8880", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x1700089A")]
	public List<ZoneData> Zones
	{
		[Token(Token = "0x6003E74")]
		[Address(RVA = "0x6E87A0", Offset = "0x6E75A0", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x1700089B")]
	public List<ActorData> Actors
	{
		[Token(Token = "0x6003E75")]
		[Address(RVA = "0x584010", Offset = "0x582E10", Length = "0x5")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x1700089C")]
	public List<PermissionsData> Permissions
	{
		[Token(Token = "0x6003E76")]
		[Address(RVA = "0x598B70", Offset = "0x597970", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x1700089D")]
	public List<FitoutData> Fitouts
	{
		[Token(Token = "0x6003E77")]
		[Address(RVA = "0x584200", Offset = "0x583000", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x1700089E")]
	public List<TownieData> Townies
	{
		[Token(Token = "0x6003E78")]
		[Address(RVA = "0x584140", Offset = "0x582F40", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x1700089F")]
	public List<StorageData> Storage
	{
		[Token(Token = "0x6003E79")]
		[Address(RVA = "0x6FC210", Offset = "0x6FB010", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008A0")]
	public List<LevelInitData.Group> InitData
	{
		[Token(Token = "0x6003E7A")]
		[Address(RVA = "0x5885D0", Offset = "0x5873D0", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008A1")]
	public ExpandableGrid<TerrainType> World
	{
		[Token(Token = "0x6003E7B")]
		[Address(RVA = "0x68E300", Offset = "0x68D100", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008A2")]
	public bool AllowTerraform
	{
		[Token(Token = "0x6003E7C")]
		[Address(RVA = "0x9B9A90", Offset = "0x9B8890", Length = "0xCE")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A3")]
	public bool CanEdit
	{
		[Token(Token = "0x6003E7D")]
		[Address(RVA = "0x9B9B60", Offset = "0x9B8960", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A4")]
	public bool HasMap
	{
		[Token(Token = "0x6003E7E")]
		[Address(RVA = "0x9B9B70", Offset = "0x9B8970", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A5")]
	public bool CanHaveWeather
	{
		[Token(Token = "0x6003E7F")]
		[Address(RVA = "0x9B9B80", Offset = "0x9B8980", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A6")]
	public bool IsInterior
	{
		[Token(Token = "0x6003E80")]
		[Address(RVA = "0x9B9B90", Offset = "0x9B8990", Length = "0xE9")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A7")]
	public bool CanModifyZones
	{
		[Token(Token = "0x6003E81")]
		[Address(RVA = "0x9B9C80", Offset = "0x9B8A80", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A8")]
	public bool SoftMapEdge
	{
		[Token(Token = "0x6003E82")]
		[Address(RVA = "0x9B9C90", Offset = "0x9B8A90", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008A9")]
	public RectInt GridBounds
	{
		[Token(Token = "0x6003E83")]
		[Address(RVA = "0x5893A0", Offset = "0x5881A0", Length = "0xE")]
		get
		{
			return default;
		}
	}

	[Token(Token = "0x170008AA")]
	public Core.Story.Story TriggerStoryOnEnter
	{
		[Token(Token = "0x6003E84")]
		[Address(RVA = "0x6FC1A0", Offset = "0x6FAFA0", Length = "0x8")]
		get
		{
			return null;
		}
	}

	[Token(Token = "0x170008AB")]
	public bool HasCustomisation
	{
		[Token(Token = "0x6003E85")]
		[Address(RVA = "0x8E3690", Offset = "0x8E2490", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008AC")]
	public bool CheckForPests
	{
		[Token(Token = "0x6003E86")]
		[Address(RVA = "0x9B9CA0", Offset = "0x9B8AA0", Length = "0x5")]
		get
		{
			return false;
		}
	}

	[Token(Token = "0x170008AD")]
	public int UIDValidatorCount
	{
		[Token(Token = "0x6003E94")]
		[Address(RVA = "0x5885C0", Offset = "0x5873C0", Length = "0x6")]
		get
		{
			return 0;
		}
	}

	[Token(Token = "0x6003E87")]
	[Address(RVA = "0x9B9CB0", Offset = "0x9B8AB0", Length = "0x106")]
	public bool TryGetCustomCamera(out string a_customCamera)
	{
		a_customCamera = null;
		return false;
	}

	[Token(Token = "0x6003E88")]
	[Address(RVA = "0x9B9DC0", Offset = "0x9B8BC0", Length = "0x739")]
	public TerrainTypeRuleset GetTerrainRulesAtPos(PositionModule.Component.LevelPosition a_position)
	{
		return null;
	}

	[Token(Token = "0x6003E89")]
	[Address(RVA = "0x9BA500", Offset = "0x9B9300", Length = "0x20E")]
	public bool CanDisplayTerrain(TerrainType a_terrain)
	{
		return false;
	}

	[Token(Token = "0x6003E8A")]
	[Address(RVA = "0x9BA710", Offset = "0x9B9510", Length = "0x209")]
	public void CreateWorld(int a_width, int a_height)
	{
	}

	[Token(Token = "0x6003E8B")]
	[Address(RVA = "0x788A80", Offset = "0x787880", Length = "0x5")]
	public EnviroDataSO GetEnviro()
	{
		return null;
	}

	[Token(Token = "0x6003E8C")]
	[Address(RVA = "0x9BA920", Offset = "0x9B9720", Length = "0x80")]
	public TerrainType GetTerrainData(int a_index)
	{
		return null;
	}

	[Token(Token = "0x6003E8D")]
	[Address(RVA = "0x9BA9B0", Offset = "0x9B97B0", Length = "0x3AD")]
	public Vector2Int Resize(int a_left, int a_top, int a_right, int a_bottom)
	{
		return default;
	}

	[Token(Token = "0x6003E8E")]
	[Address(RVA = "0x9BAD60", Offset = "0x9B9B60", Length = "0xCE")]
	public void Resize(int a_width, int a_height)
	{
	}

	[Token(Token = "0x6003E8F")]
	[Address(RVA = "0x9BAE30", Offset = "0x9B9C30", Length = "0x4C")]
	public void Rotate()
	{
	}

	[Token(Token = "0x6003E90")]
	[Address(RVA = "0x9BAE80", Offset = "0x9B9C80", Length = "0x3B0")]
	public ActorType GetActorType(UID a_guid)
	{
		return null;
	}

	[Token(Token = "0x6003E91")]
	[Address(RVA = "0x9BB240", Offset = "0x9BA040", Length = "0x1C1")]
	public ActorData GetActor(UID a_guid)
	{
		return null;
	}

	[Token(Token = "0x6003E92")]
	[Address(RVA = "0x9BB410", Offset = "0x9BA210", Length = "0x1C1")]
	public ZoneData GetZone(UID a_guid)
	{
		return null;
	}

	[Token(Token = "0x6003E93")]
	[Address(RVA = "0x9BB5E0", Offset = "0x9BA3E0", Length = "0x258")]
	public bool TryGetInitData(UID a_id, out LevelInitData.Group a_group)
	{
		a_group = null;
		return false;
	}

	[Token(Token = "0x6003E95")]
	[Address(RVA = "0x9BB840", Offset = "0x9BA640", Length = "0x61")]
	public int UIDSourceCount(int a_validatorIndex)
	{
		return 0;
	}

	[Token(Token = "0x6003E96")]
	[Address(RVA = "0x9BB8B0", Offset = "0x9BA6B0", Length = "0xCC")]
	public IUIDSource GetUIDSourceAt(int a_validatorIndex, int a_index)
	{
		return null;
	}

	[Token(Token = "0x6003E97")]
	[Address(RVA = "0x9BB980", Offset = "0x9BA780", Length = "0xEB")]
	public void SetUIDSourceAt(int a_validatorIndex, int a_index, UID a_uid)
	{
	}

	[Token(Token = "0x6003E98")]
	[Address(RVA = "0x9BBA70", Offset = "0x9BA870", Length = "0x1F")]
	public LevelData()
	{
	}
}
