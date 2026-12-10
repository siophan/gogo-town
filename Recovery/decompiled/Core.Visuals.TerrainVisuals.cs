using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Assets;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Tools.Extensions;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Visuals;

public class TerrainVisuals : GridVisualSubModule<TerrainVisuals.GridData>
{
	public class GridCellInfo
	{
		public GameObject GO;

		public bool Visible;

		public List<Renderer> Renderers;
	}

	public class GridData : _Data
	{
		public GridCellInfo[] Grid;

		public GridCellInfo[] RingBottom;

		public GridCellInfo[] RingLeft;
	}

	public static readonly Callback<GridManager.Grid> OnGridPopulated;

	private Dictionary<object, AsyncOperationHandle<GameObject>> m_tileLookup;

	public override string RootTransformName
	{
		get
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2916B]");
			if ((nint)0 == 0)
			{
				_ = 1;
			}
			return "Terrain";
		}
	}

	protected override void ClearData(GridData a_data)
	{
		ClearGridVisual(a_data);
	}

	protected override void OnGameExitInternal()
	{
		//IL_0051: Expected VT, but got I4
		base.OnGameExitInternal();
		if (m_tileLookup != null)
		{
			Dictionary<object, AsyncOperationHandle<GameObject>>.ValueCollection values = m_tileLookup.Values;
			if (values != null)
			{
				Dictionary<object, AsyncOperationHandle<GameObject>>.ValueCollection.Enumerator enumerator = default;
				while (enumerator.MoveNext())
				{
					AsyncOperationHandle<object> asyncOperationHandle = (AsyncOperationHandle<object>)0;
				}
				if (m_tileLookup != null)
				{
					m_tileLookup.Clear();
					TileVisGroupMaterialOverriderSO.ReleaseAll();
					return;
				}
			}
		}
		throw new NullReferenceException();
	}

	public override void PostInit()
	{
		//IL_002e: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		Action<LevelData.Level, int> a_listener = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800259D0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2+C0]");
		((CallbackBase<Action<LevelData.Level, int>>)0).AddListener(a_listener);
	}

	protected override void OnLevelChangedInternal(ELocalPlayerId a_playerId)
	{
		//IL_003c: Expected VT, but got I
		//IL_003c: Expected Obj, but got I
		//IL_009e: Expected Obj, but got I
		base.OnLevelChangedInternal(a_playerId);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		GridManager gridManager = default;
		GridManager.Grid activeGrid = gridManager.GetActiveGrid(a_playerId);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Visuals.TerrainVisuals)+28]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v7 (Core.Grids.GridManager+Grid)+10]");
		if (!((Dictionary<LevelData.Level, object>)num).TryGetValue((LevelData.Level)0, out var _))
		{
			GridData gridData = CreateGridData(activeGrid);
			GridManager.Grid source = gridData.Source;
			Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>> a_listener = DirtyCellRepopulate;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rcx_v9 (Core.Grids.GridManager+Grid)+40]");
			((CallbackBase<Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>>>)0).AddListener(a_listener);
			PopulateAll(gridData);
			((Callback<object>)(object)OnGridPopulated).Invoke((object)activeGrid);
		}
	}

	private void PopulateFromGrid(GridManager.Grid a_grid)
	{
		//IL_0026: Expected VT, but got I
		//IL_0026: Expected Obj, but got I
		//IL_0088: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Visuals.TerrainVisuals)+28]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_grid @ rdx (Core.Grids.GridManager+Grid)+10]");
		if (!((Dictionary<LevelData.Level, object>)num).TryGetValue((LevelData.Level)0, out var _))
		{
			GridData gridData = CreateGridData(a_grid);
			GridManager.Grid source = gridData.Source;
			Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>> a_listener = DirtyCellRepopulate;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v6 (Core.Grids.GridManager+Grid)+40]");
			((CallbackBase<Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>>>)0).AddListener(a_listener);
			PopulateAll(gridData);
			((Callback<object>)(object)OnGridPopulated).Invoke((object)a_grid);
		}
	}

	private unsafe void DirtyCellRepopulate(Grid2D a_grid, HashSet<Grid2D<GridCell>.CellUpdateInfo> DirtyCells)
	{
		//IL_001e: Expected I, but got Obj
		//IL_002c: Expected I, but got Obj
		//IL_003c: Expected Obj, but got I
		//IL_0078: Expected Obj, but got I
		//IL_00c3: Expected Obj, but got I
		//IL_0c32: Expected Obj, but got I
		//IL_0c36: Expected Obj, but got I4
		//IL_018a: Expected Obj, but got I
		//IL_0303: Expected Obj, but got I8
		//IL_01be: Expected Obj, but got I4
		//IL_0d0b: Invalid comparison between VT and I4
		//IL_0207: Expected VT, but got I
		//IL_0221: Expected VT, but got I
		//IL_026d: Expected VT, but got I
		//IL_0a79: Expected Obj, but got Ref
		//IL_037c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0381: Expected Obj, but got Unknown
		//IL_03ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f4: Expected Obj, but got Unknown
		//IL_02dd: Expected VT, but got I
		//IL_051b: Expected Obj, but got I
		//IL_0520: Expected I, but got Obj
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c4: Expected Obj, but got Unknown
		//IL_0922: Expected Obj, but got I
		//IL_093c: Expected Obj, but got I
		//IL_094c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0951: Expected Obj, but got Unknown
		//IL_064d: Expected Obj, but got I
		//IL_0490: Expected Obj, but got I
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b2: Expected I4, but got Unknown
		//IL_04fe: Expected Obj, but got I
		//IL_0966: Expected Obj, but got I
		//IL_0667: Expected Obj, but got I
		//IL_0677: Unknown result type (might be due to invalid IL or missing references)
		//IL_067c: Expected Obj, but got Unknown
		//IL_0a21: Expected Obj, but got I
		//IL_0a31: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a36: Expected I4, but got Unknown
		//IL_0818: Expected Obj, but got I
		//IL_05a0: Expected Obj, but got I
		//IL_082d: Expected Obj, but got I
		//IL_05d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d5: Expected Obj, but got Unknown
		//IL_05dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e2: Expected Obj, but got Unknown
		//IL_05ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ef: Expected I4, but got Unknown
		//IL_05f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fc: Expected I4, but got Unknown
		//IL_0733: Expected Obj, but got I
		//IL_07e5: Expected Obj, but got I
		//IL_0748: Expected Obj, but got I
		//IL_07fa: Expected Obj, but got I
		//IL_09fe: Expected Obj, but got I
		//IL_0887: Expected Obj, but got I
		if (a_grid != null)
		{
			nint num = (nint)a_grid;
			nint num2 = (nint)typeof(GridManager.Grid);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ rdx_v4 (Il2CppClass<Core.Grids.GridManager+Grid>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r8_v3 (Il2CppClass<Core.Grids.Grid2D>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ rdx_v4 (Il2CppClass<Core.Grids.GridManager+Grid>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r8_v3 (Il2CppClass<Core.Grids.Grid2D>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v250 @ rax_v12+FFFFFFF8+v92 @ rax_v11*8]");
				if (0 == (nint)typeof(GridManager.Grid))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Visuals.TerrainVisuals)+28]");
					if (((Dictionary<LevelData.Level, object>)0).TryGetValue(a_grid.m_level, out var value))
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ stack_-168_v4 (System.Object)+10]");
						bool flag = false;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Visuals.TerrainVisuals)+28]");
						AssetManager assetManager = (AssetManager)((Dictionary<LevelData.Level, GridData>)0).TryGetValue(a_grid.m_level, out *(GridData*)(&value));
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+10]");
						bool flag2 = assetManager.GetLevelSOByLevelIndex(0)?.m_softMapEdge ?? true;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
						nint num4 = 0;
						HashSet<Grid2D<GridCell>.CellUpdateInfo>.Enumerator enumerator = default;
						HashSet<Vector2Int> hashSet2 = default;
						object obj6 = default;
						Vector2Int vector2Int = default;
						object obj7 = default;
						object obj11 = default;
						TerrainVisuals terrainVisuals = default;
						while (true)
						{
							if (enumerator.MoveNext())
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+28]");
								HashSet<Vector2Int> hashSet = (HashSet<Vector2Int>)0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+28]");
								if ((nint)0 != 0)
								{
									object obj3 = 0 * 88;
									Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,4\"");
									bool flag3 = hashSet2 == null;
									hashSet = hashSet2;
									if (!flag3)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v981 @ rax_v183+20+v435 @ stack_-130_v5 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)]");
										bool flag4 = hashSet2.AddIfNotPresent((Vector2Int)0);
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v981 @ rax_v183+20+v435 @ stack_-130_v5 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)]");
										Vector2Int value2 = (Vector2Int)(-1);
										bool flag5 = hashSet2 == null;
										hashSet = hashSet2;
										if (!flag5)
										{
											bool flag6 = hashSet2.AddIfNotPresent(value2);
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v981 @ rax_v183+20+v435 @ stack_-130_v5 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)]");
											Vector2Int value3 = (Vector2Int)(-1);
											bool flag7 = hashSet2 == null;
											hashSet = hashSet2;
											if (!flag7)
											{
												bool flag8 = hashSet2.AddIfNotPresent(value3);
												bool flag9 = hashSet2 == null;
												hashSet = hashSet2;
												if (flag9)
												{
													break;
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v981 @ rax_v183+20+v435 @ stack_-130_v5 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)]");
												bool flag10 = hashSet2.AddIfNotPresent((Vector2Int)0);
												num4 = 0;
												continue;
											}
											throw new NullReferenceException();
										}
										throw new NullReferenceException();
									}
									throw new NullReferenceException();
								}
								throw new NullReferenceException();
							}
							object obj4 = 6525548896L;
							HashSet<Grid2D<GridCell>.CellUpdateInfo> hashSet3 = DirtyCells;
							while (true)
							{
								object obj5 = obj6;
								while (true)
								{
									int num6;
									object obj14;
									if (vector2Int != (Vector2Int)(object)0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v486 @ stack_-128_v27 (UnityEngine.Vector2Int)+38]");
										if (obj7 == null)
										{
											while (true)
											{
												object obj8 = obj5;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v486 @ stack_-128_v27 (UnityEngine.Vector2Int)+24]");
												if ((nint)obj8 < 0)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v486 @ stack_-128_v27 (UnityEngine.Vector2Int)+18]");
													num4 = 0;
													object obj9 = obj5 + 2;
													object obj10 = obj9 + obj9;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+v1338 @ rax_v108*8]");
													if ((nint)0 >= (nint)0)
													{
														break;
													}
													obj5++;
													continue;
												}
												bool flag11 = ((HashSet<Vector2Int>)(&obj11)).AddIfNotPresent(vector2Int);
												return;
											}
											object obj12 = obj5 + obj5;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
											int num5 = 0;
											obj5++;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
											num6 = (int)((nint)0 >> 32);
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
											if ((nint)0 >= (nint)0 && num6 >= 0)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
												nint num7 = 0;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+14]");
												if (num7 < 0)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+18]");
													object obj13 = (nint)num6 - (nint)0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+18]");
													int num8 = (int)((nint)num6 ^ (nint)0);
													int num9 = num6 ^ obj13;
													int num10 = num8 & num9;
													bool flag12 = num10 < 0;
													bool flag13 = (nint)obj13 < 0;
													bool flag14 = flag13 != flag12;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+18]");
													obj14 = 0;
													num4 = (flag14 ? 1 : 0);
													goto IL_0c7c;
												}
											}
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+18]");
											obj14 = 0;
											num4 = unchecked((nint)null);
											goto IL_0c7c;
										}
										object obj15 = new InvalidOperationException();
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FCAD0");
										throw obj15;
									}
									throw new NullReferenceException();
									IL_08b3:
									object a_data = value;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
									terrainVisuals.PopulateEdge((GridData)a_data, 0, num6);
									obj6 = obj5;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
									num4 = 0;
									bool flag15;
									flag = flag15;
									break;
									IL_0c7c:
									if (flag2)
									{
										if (num4 != 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
											if ((nint)0 > (nint)0 && num6 > 0)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+14]");
												object obj16 = -1;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
												if (0 < (nint)obj16)
												{
													object obj17 = obj14 - 1;
													object obj18 = num6 - obj17;
													int num11 = num6 ^ obj17;
													int num12 = num6 ^ obj18;
													int num13 = num11 & num12;
													bool flag16 = num13 < 0;
													bool flag17 = (nint)obj18 < 0;
													flag15 = flag17 != flag16;
													goto IL_063d;
												}
											}
										}
										bool flag18 = num4 != 0;
										flag15 = false;
										if (flag18)
										{
											goto IL_063d;
										}
										if (num6 == -1)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
											if ((nint)0 >= (nint)(-1))
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
												nint num14 = 0;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+14]");
												if (num14 < 0)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ stack_-168_v4 (System.Object)+28]");
													object obj19 = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1571 @ rcx_v91+28+v2363 @ rbx_v37 (System.Int32)*8]");
													hashSet3 = (HashSet<Grid2D<GridCell>.CellUpdateInfo>)0;
													flag15 = false;
													goto IL_0c95;
												}
											}
										}
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
										bool flag19 = (nint)0 != -1;
										flag15 = false;
										if (!flag19)
										{
											bool flag20 = num6 < 0;
											flag15 = false;
											if (!flag20)
											{
												bool flag21 = num6 >= (nint)obj14;
												flag15 = false;
												if (!flag21)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ stack_-168_v4 (System.Object)+30]");
													object obj20 = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1934 @ rcx_v90+20+v1419 @ rbx_v38 (System.Int32)*8]");
													hashSet3 = (HashSet<Grid2D<GridCell>.CellUpdateInfo>)0;
													flag15 = false;
													goto IL_0c95;
												}
											}
										}
										goto IL_08b3;
									}
									if (num4 == 0)
									{
										continue;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ stack_-168_v4 (System.Object)+20]");
									object obj21 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+14]");
									object obj22 = (nint)num6 * (nint)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
									object obj23 = obj22 + 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2333 @ rcx_v66+20+v2657 @ rax_v113*8]");
									HashSet<Grid2D<GridCell>.CellUpdateInfo> hashSet4 = (HashSet<Grid2D<GridCell>.CellUpdateInfo>)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2333 @ rcx_v66+20+v2657 @ rax_v113*8]");
									bool flag22 = (nint)0 == 0;
									object obj24 = obj4;
									if (!flag22)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1422 @ rsi_v28 (System.Collections.Generic.HashSet`1<Core.Grids.Grid2D`1<Core.Grids.GridCell>+CellUpdateInfo<Core.Grids.GridCell>>)+10]");
										flag = false;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1422 @ rsi_v28 (System.Collections.Generic.HashSet`1<Core.Grids.Grid2D`1<Core.Grids.GridCell>+CellUpdateInfo<Core.Grids.GridCell>>)+10]");
										bool flag24;
										if ((int)(~(nint)0) == 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+10]");
											bool flag23 = (nint)0 == 0;
											flag24 = !flag23;
										}
										else
										{
											flag24 = false;
										}
										bool flag25 = !flag24;
										obj24 = obj4;
										if (!flag25)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1422 @ rsi_v28 (System.Collections.Generic.HashSet`1<Core.Grids.Grid2D`1<Core.Grids.GridCell>+CellUpdateInfo<Core.Grids.GridCell>>)+10]");
											GameObjectExtensions.SafeDestroy((GameObject)0);
											obj24 = obj4;
										}
									}
									goto IL_0a0c;
									IL_0a0c:
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+14]");
									object obj25 = (nint)num6 * (nint)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
									int num15 = 0 + obj25;
									terrainVisuals.Populate((GridData)value, num15);
									obj6 = obj5;
									obj4 = obj24;
									num4 = num15;
									hashSet3 = hashSet4;
									break;
									IL_063d:
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ stack_-168_v4 (System.Object)+20]");
									object obj26 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1417 @ r14_v29 (System.Boolean)+14]");
									object obj27 = (nint)num6 * (nint)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v541 @ r8_v38 (Il2CppMethodInfo)+28+v2362 @ rbx_v36*8]");
									object obj28 = obj27 + 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1469 @ rcx_v87+20+v2705 @ rax_v151*8]");
									hashSet3 = (HashSet<Grid2D<GridCell>.CellUpdateInfo>)0;
									goto IL_0c95;
									IL_0c95:
									if (hashSet3 != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1421 @ rsi_v33 (System.Collections.Generic.HashSet`1<Core.Grids.Grid2D`1<Core.Grids.GridCell>+CellUpdateInfo<Core.Grids.GridCell>>)+10]");
										obj4 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1421 @ rsi_v33 (System.Collections.Generic.HashSet`1<Core.Grids.Grid2D`1<Core.Grids.GridCell>+CellUpdateInfo<Core.Grids.GridCell>>)+10]");
										bool flag27;
										if ((nint)0 != 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2671 @ r15_v29+10]");
											bool flag26 = (nint)0 == 0;
											flag27 = !flag26;
										}
										else
										{
											flag27 = false;
										}
										if (flag27)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1421 @ rsi_v33 (System.Collections.Generic.HashSet`1<Core.Grids.Grid2D`1<Core.Grids.GridCell>+CellUpdateInfo<Core.Grids.GridCell>>)+10]");
											GameObjectExtensions.SafeDestroy((GameObject)0);
										}
									}
									obj24 = obj4;
									flag = flag15;
									hashSet4 = hashSet3;
									if (!flag15)
									{
										goto IL_08b3;
									}
									goto IL_0a0c;
								}
							}
						}
						throw new NullReferenceException();
					}
					Exception ex = new Exception("Unable to find data for grid");
					ex..ctor("Unable to find data for grid");
					throw ex;
				}
			}
		}
		Exception ex2 = new Exception("TryGetActiveGrid Requires GridManager.Grid, not Grid2D");
		ex2..ctor("TryGetActiveGrid Requires GridManager.Grid, not Grid2D");
		throw ex2;
	}

	private void ClearGridVisual(GridData a_data)
	{
		//IL_0027: Expected Obj, but got I
		//IL_0077: Expected Obj, but got I
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Expected Obj, but got Unknown
		//IL_00cb: Expected Obj, but got I4
		//IL_00d4: Expected Obj, but got I4
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Expected Obj, but got Unknown
		//IL_017b: Expected Obj, but got I4
		//IL_0184: Expected Obj, but got I4
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Expected Obj, but got Unknown
		//IL_0248: Expected Obj, but got I4
		//IL_0251: Expected Obj, but got I4
		//IL_00f7: Expected Obj, but got I
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Expected Obj, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Expected Obj, but got Unknown
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Expected Obj, but got Unknown
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Expected Obj, but got Unknown
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Expected Obj, but got Unknown
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Expected Obj, but got Unknown
		//IL_01bf: Expected Obj, but got I
		//IL_028c: Expected Obj, but got I
		GridManager.Grid source = a_data.Source;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rax_v6 (Core.Grids.GridManager+Grid)+40]");
		object obj = 0;
		Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>> item = DirtyCellRepopulate;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rbx_v3+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rbx_v3+10]");
			bool flag = ((List<object>)0).Remove(item);
		}
		if (a_data.Grid != null)
		{
			GridCellInfo[] grid = a_data.Grid;
			object obj2 = a_data.Grid + 32;
			object obj3 = 0;
			object obj4 = 0;
			while ((nint)obj4 < grid.Length)
			{
				object obj5 = obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rcx_v28+10]");
				GameObjectExtensions.SafeDestroy((GameObject)0);
				obj3++;
				obj2 += 8;
				obj4 = obj3;
			}
			a_data.Grid = null;
		}
		if (a_data.RingBottom != null)
		{
			GridCellInfo[] ringBottom = a_data.RingBottom;
			object obj6 = a_data.RingBottom + 32;
			object obj7 = 0;
			object obj8 = 0;
			while ((nint)obj8 < ringBottom.Length)
			{
				object obj9 = obj6;
				if (obj6 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v531 @ rcx_v21+10]");
					GameObjectExtensions.SafeDestroy((GameObject)0);
				}
				obj7++;
				obj6 += 8;
				obj8 = obj7;
			}
			a_data.RingBottom = null;
		}
		if (a_data.RingLeft == null)
		{
			return;
		}
		GridCellInfo[] ringLeft = a_data.RingLeft;
		object obj10 = a_data.RingLeft + 32;
		object obj11 = 0;
		object obj12 = 0;
		while ((nint)obj12 < ringLeft.Length)
		{
			object obj13 = obj10;
			if (obj10 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v562 @ rcx_v14+10]");
				GameObjectExtensions.SafeDestroy((GameObject)0);
			}
			obj11++;
			obj10 += 8;
			obj12 = obj11;
		}
		a_data.RingLeft = null;
	}

	private void PopulateAll(GridData a_data)
	{
		//IL_011e: Expected Obj, but got I
		//IL_017b: Expected Obj, but got I
		//IL_024c: Expected Obj, but got I
		//IL_01b1: Expected Obj, but got I
		//IL_01c3: Expected Obj, but got I
		//IL_02e3: Expected I4, but got I8
		//IL_0483: Unknown result type (might be due to invalid IL or missing references)
		//IL_0488: Expected Obj, but got Unknown
		//IL_00d3: Expected Obj, but got I4
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Expected Obj, but got Unknown
		//IL_01e9: Expected Obj, but got I4
		//IL_03e2: Expected Obj, but got I4
		//IL_062b: Expected I4, but got I8
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0425: Expected I4, but got Unknown
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_044e: Expected Obj, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Obj, but got Unknown
		//IL_00f9: Expected Obj, but got I4
		//IL_0674: Expected I4, but got I8
		//IL_0343: Expected I4, but got Obj
		//IL_035a: Unknown result type (might be due to invalid IL or missing references)
		//IL_035f: Expected Obj, but got Unknown
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Expected Obj, but got Unknown
		//IL_02b3: Expected I4, but got I8
		GridManager.Grid source = a_data.Source;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+1C]");
		GridCellInfo[] grid = new GridCellInfo[0];
		a_data.Grid = grid;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+10]");
		AssetManager assetManager = default;
		LevelData levelSOByLevelIndex = assetManager.GetLevelSOByLevelIndex(0);
		if ((object)levelSOByLevelIndex != null && !levelSOByLevelIndex.m_softMapEdge)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
			if ((nint)0 <= (nint)0)
			{
				return;
			}
			object obj = 0;
			object obj7;
			do
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
				bool flag = (nint)0 == 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
				bool flag2 = (nint)0 <= (nint)0;
				object obj2 = 0;
				if (!flag2)
				{
					object obj5;
					do
					{
						int a_cellIndex = (int)(obj + obj2);
						Populate(a_data, a_cellIndex);
						obj2++;
						object obj3 = obj2;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
						object obj4 = obj3 - 0;
						flag = obj4 == null;
						obj5 = obj2;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
					}
					while ((nint)obj5 < 0);
				}
				object obj6 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
				obj = obj6 + 0;
				obj7 = !flag;
			}
			while (obj7 != null);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
		object obj8 = (nint)0 + (nint)1;
		GridCellInfo[] ringBottom = new GridCellInfo[obj8];
		a_data.RingBottom = ringBottom;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
		GridCellInfo[] ringLeft = new GridCellInfo[0];
		a_data.RingLeft = ringLeft;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
		object obj9 = -1;
		if ((nint)obj9 > 1)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
			object obj10 = -1;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
			object obj11 = 0;
			object obj15;
			do
			{
				object obj12 = obj10 - 1;
				bool flag3 = obj12 == null;
				bool flag4 = (nint)obj10 <= 1;
				int num = 1;
				if (!flag4)
				{
					do
					{
						int a_cellIndex2 = obj11 + num;
						Populate(a_data, a_cellIndex2);
						num++;
						object obj13 = num - obj10;
						flag3 = obj13 == null;
					}
					while (num < (nint)obj10);
				}
				object obj14 = obj11;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
				obj11 = obj14 + 0;
				obj15 = !flag3;
			}
			while (obj15 != null);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
			bool flag5 = (nint)0 <= (nint)1;
			int num2 = 0;
			int num3 = 0;
			if (flag5)
			{
				int num4;
				do
				{
					PopulateEdge(a_data, num2, 0);
					num2++;
					num4 = num2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
				}
				while ((nint)num4 < (nint)0);
			}
			else
			{
				int num5;
				do
				{
					PopulateEdge(a_data, num3, 0);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
					int a_yBase = (int)(-1);
					PopulateEdge(a_data, num3, a_yBase);
					num3++;
					num5 = num3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
				}
				while ((nint)num5 < (nint)0);
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
		object obj16 = -1;
		int num8;
		if ((nint)obj16 > 1)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
			bool flag6 = (nint)0 <= (nint)1;
			int num6 = 1;
			int num7 = 1;
			if (!flag6)
			{
				do
				{
					PopulateEdge(a_data, 0, num7);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
					int a_xBase = (int)(-1);
					PopulateEdge(a_data, a_xBase, num7);
					num7++;
				}
				while (num7 < (nint)obj16);
				num8 = -1;
				goto IL_0614;
			}
			do
			{
				PopulateEdge(a_data, 0, num6);
				num6++;
			}
			while (num6 < (nint)obj16);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
		bool flag7 = 0L <= 4294967295L;
		num8 = -1;
		if (flag7)
		{
			goto IL_02f1;
		}
		goto IL_0614;
		IL_02f1:
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
		bool flag8 = (nint)0 <= (nint)0;
		int num9 = 0;
		if (!flag8)
		{
			int num10;
			do
			{
				PopulateEdge(a_data, -1, num9);
				num9++;
				num10 = num9;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+18]");
			}
			while ((nint)num10 < (nint)0);
		}
		return;
		IL_0614:
		int num11;
		do
		{
			PopulateEdge(a_data, num8, -1);
			num8++;
			num11 = num8;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r14_v2 (Core.Grids.GridManager+Grid)+14]");
		}
		while ((nint)num11 < (nint)0);
		goto IL_02f1;
	}

	private unsafe void Populate(GridData a_data, int a_cellIndex)
	{
		//IL_00e1: Expected Obj, but got I
		//IL_0109: Expected Obj, but got I
		//IL_012c: Expected Obj, but got I
		//IL_014b: Expected VT, but got I4
		//IL_0175: Expected VT, but got Ref
		//IL_0175: Expected VT, but got Ref
		//IL_0880: Expected Obj, but got I4
		//IL_0270: Expected Obj, but got I
		//IL_022c: Expected I4, but got Obj
		//IL_096d: Expected Obj, but got I4
		//IL_0200: Expected I4, but got Obj
		//IL_08c0: Expected I4, but got Obj
		//IL_070c: Expected I, but got Obj
		//IL_02cd: Expected VT, but got Ref
		//IL_02cd: Expected VT, but got Ref
		//IL_076a: Expected Obj, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180025D30");
		object obj = default;
		if (obj == null)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180039F10");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180039F10");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180039F10");
		HashSet<TerrainType> hashSet = (HashSet<TerrainType>)(object)new HashSet<object>();
		object obj2 = default;
		bool flag = ((HashSet<object>)(object)hashSet).AddIfNotPresent(obj2);
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v537 @ rax_v8+20]");
		bool flag2 = ((HashSet<object>)(object)hashSet).AddIfNotPresent((object)0);
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v538 @ rax_v9+20]");
		bool flag3 = ((HashSet<object>)(object)hashSet).AddIfNotPresent((object)0);
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v818 @ rax_v10+20]");
		bool flag4 = ((HashSet<object>)(object)hashSet).AddIfNotPresent((object)0);
		HashSet<TerrainType> hashSet2 = hashSet;
		AsyncOperationHandle<GameObject> asyncOperationHandle = (AsyncOperationHandle<GameObject>)0;
		GameObject gameObject = null;
		HashSet<TerrainType>.Enumerator enumerator = default;
		GridCell gridCell = default;
		GridCell gridCell2 = default;
		ref TileVisGroupSO.TileVisDef reference = default;
		bool flag10;
		bool flag7;
		if (enumerator.MoveNext())
		{
			TerrainType terrainType = null;
			object obj3 = default;
			object obj4 = default;
			DeriveEdgeBitMask(null, (GridCell)(&obj3), (GridCell)(&obj4), gridCell, gridCell2, out reference);
			bool flag5 = obj2 == null;
			bool flag6 = !flag5;
			object obj5 = !flag6;
			flag7 = true;
			if (obj5 == null)
			{
				bool flag8;
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v858 @ stack_-3D0 (System.Object)+10]");
					flag8 = (nint)0 == 0;
					flag7 = (byte)(int)typeof(UnityEngine.Object) != 0;
				}
				else
				{
					flag8 = ((UnityEngine.Object)terrainType).m_CachedPtr == (IntPtr)0;
					flag7 = (byte)(int)typeof(UnityEngine.Object) != 0;
				}
				bool flag9 = !flag8;
				flag10 = flag7;
				if (flag9)
				{
					goto IL_094b;
				}
			}
			GridManager.Grid source = a_data.Source;
			if (a_data.Source != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1429 @ rdx_v78 (Core.Grids.GridManager+Grid)+28]");
				object obj6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1429 @ rdx_v78 (Core.Grids.GridManager+Grid)+28]");
				if ((nint)0 != 0)
				{
					flag10 = (byte)(a_cellIndex * 88) != 0;
					goto IL_094b;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		if ((object)gameObject != null && ((UnityEngine.Object)gameObject).m_CachedPtr != (IntPtr)0)
		{
			List<Renderer> list = new List<Renderer>();
			gameObject.GetComponentsInChildren(includeInactive: true, list);
			GridCellInfo gridCellInfo = new GridCellInfo();
			gridCellInfo.GO = gameObject;
			gridCellInfo.Renderers = list;
			GameObject grid = (GameObject)(object)a_data.Grid;
			nint num = (nint)grid;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2367 @ rdx_v20 (Il2CppClass<UnityEngine.GameObject>)+40]");
			((GameObject)(object)gridCellInfo).GetComponentsInChildren(false, list);
			object obj7 = default;
			if (obj7 == null)
			{
				ArrayTypeMismatchException ex = new ArrayTypeMismatchException();
				throw ex;
			}
			grid.GetComponentsInChildren((byte)a_cellIndex != 0, (List<Renderer>)(object)gridCellInfo);
			GridCellInfo gridCellInfo2 = default;
			((GameObject)(&gridCellInfo2)).GetComponentsInChildren(includeInactive: false, (List<Renderer>)(object)gridCellInfo);
		}
		return;
		IL_094b:
		TileVisGroupSO.TileVisDef tileVisDef = default;
		bool flag11 = tileVisDef != TileVisGroupSO.TileVisDef.FLOOR;
		TileVisGroupSO.TileVisDef tileVisDef2 = tileVisDef;
		TerrainVisuals terrainVisuals = (TerrainVisuals)flag10;
		if (!flag11)
		{
			object obj8 = default;
			if (DetectFloorRim(a_data.Source, null, (GridCell)(&obj8), gridCell, gridCell2, (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference)))
			{
				tileVisDef2 = TileVisGroupSO.TileVisDef.FLOOR_RIM;
				terrainVisuals = this;
			}
			else
			{
				tileVisDef2 = tileVisDef;
				terrainVisuals = this;
			}
		}
		flag7 = (byte)(int)terrainVisuals != 0;
		throw new NullReferenceException();
	}

	private unsafe void PopulateEdge(GridData a_data, int a_xBase, int a_yBase)
	{
		//IL_0d5b: Expected Obj, but got I4
		//IL_0076: Expected Obj, but got I4
		//IL_008e: Expected Obj, but got I4
		//IL_04ad: Expected Obj, but got I4
		//IL_04bb: Expected Obj, but got I4
		//IL_04c8: Expected I4, but got Obj
		//IL_04eb: Expected VT, but got I4
		//IL_0513: Expected VT, but got Ref
		//IL_0513: Expected VT, but got Ref
		//IL_0618: Expected VT, but got Ref
		//IL_0618: Expected VT, but got Ref
		//IL_0a64: Expected I4, but got Obj
		//IL_0582: Expected Obj, but got I
		//IL_0aa9: Expected I4, but got Obj
		//IL_05eb: Expected Obj, but got I4
		//IL_0caa: Expected I4, but got Obj
		//IL_0c1b: Expected I4, but got Obj
		//IL_0cc0: Expected I, but got Obj
		//IL_0c31: Expected I, but got Obj
		//IL_0d30: Expected Obj, but got Ref
		//IL_0b6d: Expected I, but got Obj
		//IL_0bd0: Expected Obj, but got Ref
		bool flag2;
		bool flag6 = default;
		TerrainType terrainType;
		if (a_data != null)
		{
			GridManager.Grid source = a_data.Source;
			if (a_data.Source != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				object obj = a_xBase + 1;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				object obj2 = a_xBase + 1;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				object obj3 = default;
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1175 @ stack_-3F0 (System.Object)+10]");
					bool flag = (nint)0 == 0;
					flag2 = !flag;
				}
				else
				{
					flag2 = false;
				}
				object obj4 = default;
				bool flag4;
				if (obj4 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1325 @ stack_-270 (System.Object)+10]");
					bool flag3 = (nint)0 == 0;
					flag4 = !flag3;
				}
				else
				{
					flag4 = false;
				}
				object obj5 = default;
				if (obj5 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1987 @ stack_-2D0 (System.Object)+10]");
					bool flag5 = (nint)0 == 0;
					flag6 = !flag5;
				}
				else
				{
					flag6 = false;
				}
				object obj6 = default;
				bool flag8;
				if (obj6 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2634 @ stack_-330 (System.Object)+10]");
					bool flag7 = (nint)0 == 0;
					flag8 = !flag7;
				}
				else
				{
					flag8 = false;
				}
				if (!flag2 && !flag4 && !flag6 && !flag8)
				{
					if (a_yBase == -1 && a_xBase >= -1)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rbx_v23 (Core.Grids.GridManager+Grid)+14]");
						if ((nint)a_xBase < (nint)0)
						{
							GridCellInfo[] ringBottom = a_data.RingBottom;
							if (a_data.RingBottom == null)
							{
								goto IL_0d53;
							}
							int num = a_xBase + 1;
							int num2 = num;
							goto IL_0f0a;
						}
					}
					if (a_xBase != -1 || a_yBase < 0)
					{
						return;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rbx_v23 (Core.Grids.GridManager+Grid)+18]");
					if ((nint)a_yBase >= (nint)0)
					{
						return;
					}
					if (a_data.RingLeft != null)
					{
						int num2 = a_yBase;
						GridCellInfo[] ringBottom = a_data.RingLeft;
						goto IL_0f0a;
					}
				}
				else
				{
					HashSet<TerrainType> hashSet = (HashSet<TerrainType>)(object)new HashSet<object>();
					if (flag2)
					{
						if (hashSet == null)
						{
							goto IL_0d53;
						}
						bool flag9 = ((HashSet<object>)(object)hashSet).AddIfNotPresent(obj3);
					}
					if (flag4)
					{
						if (hashSet == null)
						{
							goto IL_0d53;
						}
						bool flag10 = ((HashSet<object>)(object)hashSet).AddIfNotPresent(obj4);
					}
					if (flag6)
					{
						if (hashSet == null)
						{
							goto IL_0d53;
						}
						bool flag11 = ((HashSet<object>)(object)hashSet).AddIfNotPresent(obj5);
					}
					if (flag8)
					{
						if (hashSet == null)
						{
							goto IL_0d53;
						}
						bool flag12 = ((HashSet<object>)(object)hashSet).AddIfNotPresent(obj6);
					}
					bool flag13 = default;
					if (flag2)
					{
						int num3 = (flag13 ? 1 : 0);
					}
					else
					{
						object obj7 = a_xBase * 73856093;
						object obj8 = a_yBase * 19349663;
						int num4 = obj7 ^ obj8;
						int num3 = num4;
					}
					if (hashSet != null)
					{
						HashSet<TerrainType> hashSet2 = hashSet;
						AsyncOperationHandle<GameObject> asyncOperationHandle = (AsyncOperationHandle<GameObject>)0;
						UnityEngine.Object obj9 = null;
						HashSet<TerrainType>.Enumerator enumerator = default;
						if (enumerator.MoveNext())
						{
							TerrainVisuals terrainVisuals = default;
							bool flag14 = default;
							object obj10 = default;
							GridCell gridCell = default;
							GridCell gridCell2 = default;
							ref TileVisGroupSO.TileVisDef reference = default;
							terrainVisuals.DeriveEdgeBitMask(null, (GridCell)(&flag14), (GridCell)(&obj10), gridCell, gridCell2, out reference);
							bool flag15 = !flag2;
							TerrainVisuals terrainVisuals2 = terrainVisuals;
							TerrainVisuals terrainVisuals3 = terrainVisuals;
							if (!flag15)
							{
								bool flag16 = null == (UnityEngine.Object)obj3;
								bool flag17 = !flag16;
								terrainVisuals3 = null;
								if (!flag17)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rbx_v23 (Core.Grids.GridManager+Grid)+28]");
									object obj11 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rbx_v23 (Core.Grids.GridManager+Grid)+28]");
									bool flag18 = (nint)0 == 0;
									terrainType = null;
									if (flag18)
									{
										throw new NullReferenceException();
									}
									bool flag19 = flag13;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v616 @ rdi_v44+18]");
									bool flag20 = (nint)(flag19 ? 1 : 0) >= (nint)0;
									terrainType = null;
									if (flag20)
									{
										throw new IndexOutOfRangeException();
									}
									terrainVisuals3 = (TerrainVisuals)((flag13 ? 1 : 0) * 88);
								}
								terrainVisuals2 = terrainVisuals;
							}
							TileVisGroupSO.TileVisDef tileVisDef = default;
							bool flag21 = tileVisDef != TileVisGroupSO.TileVisDef.FLOOR;
							TileVisGroupSO.TileVisDef tileVisDef2 = tileVisDef;
							if (!flag21)
							{
								bool flag22 = default;
								if (terrainVisuals2.DetectFloorRim(a_data.Source, null, (GridCell)(&flag22), gridCell, gridCell2, (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference)))
								{
									tileVisDef2 = TileVisGroupSO.TileVisDef.FLOOR_RIM;
								}
								else
								{
									tileVisDef2 = tileVisDef;
								}
							}
							throw new NullReferenceException();
						}
						if (!(obj9 != null))
						{
							goto IL_0d35;
						}
						List<Renderer> list = new List<Renderer>();
						bool flag23 = (object)obj9 == null;
						flag6 = (byte)(int)list != 0;
						if (!flag23)
						{
							((GameObject)obj9).GetComponentsInChildren(true, list);
							GridCellInfo gridCellInfo = new GridCellInfo();
							bool flag24 = gridCellInfo == null;
							flag6 = (byte)(int)list != 0;
							if (!flag24)
							{
								gridCellInfo.GO = (GameObject)obj9;
								gridCellInfo.Renderers = list;
								GridCellInfo gridCellInfo2 = default;
								if (!flag2 || a_xBase < 0 || a_yBase < 0)
								{
									bool includeInactive;
									GameObject gameObject;
									if (a_yBase != -1)
									{
										GridCellInfo[] ringLeft = a_data.RingLeft;
										bool flag25 = a_data.RingLeft == null;
										flag6 = (byte)(int)list != 0;
										if (flag25)
										{
											goto IL_0d53;
										}
										nint num5 = (nint)ringLeft;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4440 @ rdx_v50 (Il2CppClass<GridCellInfo[]>)+40]");
										((GameObject)(object)gridCellInfo).GetComponentsInChildren(false, list);
										object obj12 = default;
										if (obj12 == null)
										{
											ArrayTypeMismatchException ex = new ArrayTypeMismatchException();
											throw ex;
										}
										includeInactive = (byte)a_yBase != 0;
										gameObject = (GameObject)(object)a_data.RingLeft;
									}
									else
									{
										GridCellInfo[] ringBottom2 = a_data.RingBottom;
										bool flag26 = a_data.RingBottom == null;
										flag6 = (byte)(int)list != 0;
										if (flag26)
										{
											goto IL_0d53;
										}
										nint num6 = (nint)ringBottom2;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4441 @ rdx_v47 (Il2CppClass<GridCellInfo[]>)+40]");
										((GameObject)(object)gridCellInfo).GetComponentsInChildren(false, list);
										object obj13 = default;
										if (obj13 == null)
										{
											ArrayTypeMismatchException ex2 = new ArrayTypeMismatchException();
											throw ex2;
										}
										bool flag27 = (byte)(a_xBase + 1) != 0;
										includeInactive = flag27;
										gameObject = (GameObject)(object)a_data.RingBottom;
									}
									gameObject.GetComponentsInChildren(includeInactive, (List<Renderer>)(object)gridCellInfo);
									((GameObject)(&gridCellInfo2)).GetComponentsInChildren(includeInactive: false, (List<Renderer>)(object)gridCellInfo);
									goto IL_0d35;
								}
								GameObject grid = (GameObject)(object)a_data.Grid;
								bool flag28 = a_data.Grid == null;
								flag6 = flag13;
								if (!flag28)
								{
									nint num7 = (nint)grid;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4454 @ rdx_v53 (Il2CppClass<UnityEngine.GameObject>)+40]");
									((GameObject)(object)gridCellInfo).GetComponentsInChildren(false, list);
									object obj14 = default;
									if (obj14 != null)
									{
										((GameObject)(object)a_data.Grid).GetComponentsInChildren(flag13, (List<Renderer>)(object)gridCellInfo);
										((GameObject)(&gridCellInfo2)).GetComponentsInChildren(includeInactive: false, (List<Renderer>)(object)gridCellInfo);
										return;
									}
									ArrayTypeMismatchException ex3 = new ArrayTypeMismatchException();
									throw ex3;
								}
							}
						}
					}
				}
			}
		}
		goto IL_0d53;
		IL_0d53:
		terrainType = (TerrainType)flag6;
		throw new NullReferenceException();
		IL_0d35:
		if (!flag2)
		{
		}
		return;
		IL_0f0a:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
	}

	private unsafe bool DetectFloorRim(GridManager.Grid a_grid, TerrainType a_refType, GridCell a_cellLL, GridCell a_cellUL, GridCell a_cellUR, GridCell a_cellLR)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0041: Expected VT, but got Ref
		//IL_008c: Expected Obj, but got I
		//IL_009a: Expected VT, but got Ref
		//IL_0114: Expected Obj, but got I
		//IL_0122: Expected VT, but got Ref
		//IL_019c: Expected Obj, but got I
		//IL_01aa: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = a_cellLL.<Index>k__BackingField;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_cellLL @ r9 (Core.Grids.GridCell)+10]");
		_ = 0;
		_ = a_cellLL.<Agents>k__BackingField;
		_ = a_cellLL.TerrainColliderVisDef;
		GridCell a_cell = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 41));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_cellLL @ r9 (Core.Grids.GridCell)+40]");
		_ = 0;
		_ = a_cellLL.m_colliderDef;
		if (!CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cell))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+67]");
			object obj3 = 0;
			GridCell a_cell2 = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 41));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v5+10]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v5+20]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v5+30]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v5+40]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v5+50]");
			_ = 0;
			if (!CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cell2))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+6F]");
				object obj4 = 0;
				GridCell a_cell3 = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 41));
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v7+10]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v7+20]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v7+30]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v7+40]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v7+50]");
				_ = 0;
				if (!CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cell3))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+77]");
					object obj5 = 0;
					GridCell a_cell4 = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 41));
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rax_v9+10]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rax_v9+20]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rax_v9+30]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rax_v9+40]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rax_v9+50]");
					_ = 0;
					return CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cell4);
				}
			}
		}
		return true;
	}

	private bool CellHasHigherCardinalNeighbour(GridManager.Grid a_grid, TerrainType a_refType, GridCell a_cell)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected I4, but got Unknown
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected I4, but got Unknown
		//IL_00de: Expected I4, but got VT
		//IL_010b: Expected I4, but got VT
		TerrainType terrainType = a_cell.<Terrain>k__BackingField;
		if ((object)a_cell.<Terrain>k__BackingField != null && ((UnityEngine.Object)terrainType).m_CachedPtr != (IntPtr)0)
		{
			int a_x = (int)(a_cell.<Coordinates>k__BackingField - 1);
			int a_y = default;
			if (!CardinalIsHigher(a_grid, a_refType, a_x, a_y))
			{
				int a_x2 = (int)(a_cell.<Coordinates>k__BackingField + 1);
				if (!CardinalIsHigher(a_grid, a_refType, a_x2, a_y) && !CardinalIsHigher(a_grid, a_refType, (int)a_cell.<Coordinates>k__BackingField, a_y))
				{
					return CardinalIsHigher(a_grid, a_refType, (int)a_cell.<Coordinates>k__BackingField, a_y);
				}
			}
			return true;
		}
		return false;
	}

	private bool CardinalIsHigher(GridManager.Grid a_grid, TerrainType a_refType, int a_x, int a_y)
	{
		//IL_0173: Expected I4, but got Obj
		//IL_00c3: Expected Obj, but got I
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected Obj, but got Unknown
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Expected I4, but got Unknown
		if (a_grid != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
			object obj = default;
			object obj2 = default;
			if (obj != null && obj2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v226 @ stack_-40+10]");
				if ((nint)0 != 0)
				{
					if (obj2 != null && (object)a_refType != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v226 @ stack_-40+34]");
						object obj3 = -a_refType.m_sortingIndex;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v226 @ stack_-40+34]");
						int num = (int)((nint)0 ^ (nint)a_refType.m_sortingIndex);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v226 @ stack_-40+34]");
						object obj4 = 0 ^ obj3;
						int num2 = num & obj4;
						bool flag = num2 < 0;
						bool flag2 = (nint)obj3 < 0;
						bool flag3 = obj3 == null;
						bool flag4 = flag2 == flag;
						bool flag5 = !flag3;
						return flag5 & flag4;
					}
					goto IL_0165;
				}
			}
			return false;
		}
		goto IL_0165;
		IL_0165:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	private bool CompareCellMask(TerrainType a_terrainA, TerrainType a_terrainB)
	{
		//IL_013f: Expected Obj, but got I4
		//IL_0159: Expected Obj, but got I4
		//IL_010a: Expected I4, but got Obj
		bool flag = (object)a_terrainA == null;
		bool flag2 = (object)a_terrainB == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		if (obj2 == null)
		{
			bool flag4;
			if ((object)a_terrainB != null)
			{
				if ((object)a_terrainA != null)
				{
					object obj3 = (object)a_terrainA - (object)a_terrainB;
					flag4 = obj3 == null;
				}
				else
				{
					flag4 = ((UnityEngine.Object)a_terrainB).m_CachedPtr == (IntPtr)0;
				}
			}
			else
			{
				if ((object)a_terrainA == null)
				{
					goto IL_00fc;
				}
				flag4 = ((UnityEngine.Object)a_terrainA).m_CachedPtr == (IntPtr)0;
			}
			if (!flag4)
			{
				if ((object)a_terrainB != null)
				{
					return a_terrainB.CheckSameSubType(a_terrainA);
				}
				goto IL_00fc;
			}
		}
		return true;
		IL_00fc:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	private bool CompareCellMaskWithSortingIndex(TerrainType a_terrainA, TerrainType a_terrainB)
	{
		//IL_0182: Expected Obj, but got I4
		//IL_019c: Expected Obj, but got I4
		//IL_014d: Expected I4, but got Obj
		bool flag = (object)a_terrainA == null;
		bool flag2 = (object)a_terrainB == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		if (obj2 == null)
		{
			bool flag4;
			if ((object)a_terrainB != null)
			{
				if ((object)a_terrainA != null)
				{
					object obj3 = (object)a_terrainA - (object)a_terrainB;
					flag4 = obj3 == null;
				}
				else
				{
					flag4 = ((UnityEngine.Object)a_terrainB).m_CachedPtr == (IntPtr)0;
				}
			}
			else
			{
				if ((object)a_terrainA == null)
				{
					goto IL_013f;
				}
				flag4 = ((UnityEngine.Object)a_terrainA).m_CachedPtr == (IntPtr)0;
			}
			if (!flag4)
			{
				if ((object)a_terrainB == null || (object)a_terrainA == null)
				{
					goto IL_013f;
				}
				if (a_terrainB.m_sortingIndex >= a_terrainA.m_sortingIndex)
				{
					return a_terrainB.CheckSameSubType(a_terrainA);
				}
			}
		}
		return true;
		IL_013f:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	private unsafe void DeriveEdgeBitMask(TerrainType a_refType, GridCell a_cellLL, GridCell a_cellUL, GridCell a_cellUR, GridCell a_cellLR, out TileVisGroupSO.TileVisDef a_tileVisDef)
	{
		//IL_0530: Expected Obj, but got I4
		//IL_0554: Unknown result type (might be due to invalid IL or missing references)
		//IL_0559: Expected I4, but got Unknown
		//IL_014b: Expected Obj, but got I4
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Expected I4, but got Unknown
		//IL_0ab0: Expected Obj, but got I4
		//IL_099c: Expected Obj, but got I4
		//IL_072b: Expected Obj, but got I4
		//IL_0346: Expected Obj, but got I4
		//IL_0916: Expected Ref, but got VT
		//IL_0936: Expected Ref, but got VT
		//IL_0956: Expected Ref, but got VT
		//IL_08cb: Expected Obj, but got I4
		//IL_0976: Expected Ref, but got VT
		bool flag2;
		bool flag3;
		if (!a_refType.m_expandUnderNeighbourTiles)
		{
			TerrainType terrainType = a_cellLL.<Terrain>k__BackingField;
			bool flag = (object)a_cellLL.<Terrain>k__BackingField == null;
			flag2 = false;
			flag3 = false;
			if (!flag)
			{
				bool flag4 = ((UnityEngine.Object)terrainType).m_CachedPtr == (IntPtr)0;
				flag2 = false;
				flag3 = false;
				if (!flag4)
				{
					bool flag5;
					if ((object)a_cellLL.<Terrain>k__BackingField != null)
					{
						object obj = (object)a_cellLL.<Terrain>k__BackingField - (object)a_refType;
						flag5 = obj == null;
					}
					else
					{
						flag5 = ((UnityEngine.Object)a_refType).m_CachedPtr == (IntPtr)0;
					}
					if (!flag5)
					{
						bool flag6 = a_refType.CheckSameSubType(a_cellLL.<Terrain>k__BackingField);
						bool flag7 = !flag6;
						flag2 = false;
						flag3 = false;
						if (flag7)
						{
							goto IL_01be;
						}
					}
					TerrainType terrainType2 = a_cellLL.<Terrain>k__BackingField;
					object obj2 = a_refType.m_sortingIndex - terrainType2.m_sortingIndex;
					int num = a_refType.m_sortingIndex ^ terrainType2.m_sortingIndex;
					int num2 = a_refType.m_sortingIndex ^ obj2;
					int num3 = num & num2;
					bool flag8 = num3 < 0;
					bool flag9 = (nint)obj2 < 0;
					flag2 = flag9 != flag8;
					flag3 = true;
				}
			}
			goto IL_01be;
		}
		TerrainType terrainType3 = a_cellLL.<Terrain>k__BackingField;
		bool flag10 = (object)a_cellLL.<Terrain>k__BackingField == null;
		flag2 = false;
		flag3 = false;
		if (!flag10)
		{
			bool flag11 = ((UnityEngine.Object)terrainType3).m_CachedPtr == (IntPtr)0;
			flag2 = false;
			flag3 = false;
			if (!flag11)
			{
				bool flag12;
				if ((object)a_cellLL.<Terrain>k__BackingField != null)
				{
					object obj3 = (object)a_cellLL.<Terrain>k__BackingField - (object)a_refType;
					flag12 = obj3 == null;
				}
				else
				{
					flag12 = ((UnityEngine.Object)a_refType).m_CachedPtr == (IntPtr)0;
				}
				if (!flag12 && a_refType.m_sortingIndex >= terrainType3.m_sortingIndex)
				{
					bool flag13 = a_refType.CheckSameSubType(a_cellLL.<Terrain>k__BackingField);
					bool flag14 = !flag13;
					flag2 = false;
					flag3 = false;
					if (flag14)
					{
						goto IL_05a3;
					}
				}
				TerrainType terrainType4 = a_cellLL.<Terrain>k__BackingField;
				object obj4 = a_refType.m_sortingIndex - terrainType4.m_sortingIndex;
				int num4 = a_refType.m_sortingIndex ^ terrainType4.m_sortingIndex;
				int num5 = a_refType.m_sortingIndex ^ obj4;
				int num6 = num4 & num5;
				bool flag15 = num6 < 0;
				bool flag16 = (nint)obj4 < 0;
				flag2 = flag16 != flag15;
				flag3 = true;
			}
		}
		goto IL_05a3;
		IL_05a3:
		TerrainType terrainType5 = a_cellUL.<Terrain>k__BackingField;
		if ((object)a_cellUL.<Terrain>k__BackingField != null && ((UnityEngine.Object)terrainType5).m_CachedPtr != (IntPtr)0 && CompareCellMaskWithSortingIndex(a_cellUL.<Terrain>k__BackingField, a_refType))
		{
			flag3 = (byte)((flag3 ? 1u : 0u) + 2u) != 0;
			TerrainType terrainType6 = a_cellUL.<Terrain>k__BackingField;
			if (a_refType.m_sortingIndex < terrainType6.m_sortingIndex)
			{
				flag2 = true;
			}
		}
		GridCell gridCell = default;
		TerrainType terrainType7 = gridCell.<Terrain>k__BackingField;
		if ((object)gridCell.<Terrain>k__BackingField != null && ((UnityEngine.Object)terrainType7).m_CachedPtr != (IntPtr)0 && CompareCellMaskWithSortingIndex(gridCell.<Terrain>k__BackingField, a_refType))
		{
			flag3 = (byte)((flag3 ? 1u : 0u) + 4u) != 0;
			TerrainType terrainType8 = gridCell.<Terrain>k__BackingField;
			object obj5 = a_refType.m_sortingIndex - terrainType8.m_sortingIndex;
			bool flag17 = obj5 == null;
			flag2 = !flag17;
		}
		GridCell gridCell2 = default;
		TerrainType terrainType9 = gridCell2.<Terrain>k__BackingField;
		bool flag18 = (object)gridCell2.<Terrain>k__BackingField == null;
		GridCell gridCell3 = gridCell2;
		GridCell gridCell4 = gridCell;
		GridCell gridCell5;
		bool flag21;
		GridCell gridCell6;
		bool flag23;
		if (!flag18)
		{
			bool flag19 = ((UnityEngine.Object)terrainType9).m_CachedPtr == (IntPtr)0;
			gridCell3 = gridCell2;
			gridCell4 = gridCell;
			if (!flag19)
			{
				bool flag20;
				if ((object)gridCell2.<Terrain>k__BackingField != null)
				{
					object obj6 = (object)gridCell2.<Terrain>k__BackingField - (object)a_refType;
					flag20 = obj6 == null;
				}
				else
				{
					flag20 = ((UnityEngine.Object)a_refType).m_CachedPtr == (IntPtr)0;
				}
				gridCell5 = gridCell2;
				flag21 = flag3;
				gridCell6 = gridCell;
				if (!flag20)
				{
					bool flag22 = a_refType.m_sortingIndex < terrainType9.m_sortingIndex;
					gridCell5 = gridCell2;
					flag21 = flag3;
					gridCell6 = gridCell;
					if (!flag22)
					{
						flag23 = a_refType.CheckSameSubType(gridCell2.<Terrain>k__BackingField);
						gridCell5 = gridCell2;
						gridCell6 = gridCell;
						goto IL_085e;
					}
				}
				goto IL_088f;
			}
		}
		goto IL_0aa8;
		IL_0aa8:
		object obj7 = flag3;
		if ((flag3 ? 1 : 0) == 15 && (flag2 || ((GridCell*)a_cellLL)->RequiresFlatTerrainVisual() || ((GridCell*)a_cellUL)->RequiresFlatTerrainVisual() || ((GridCell*)gridCell4)->RequiresFlatTerrainVisual() || ((GridCell*)gridCell3)->RequiresFlatTerrainVisual()))
		{
			obj7 = 16;
		}
		return;
		IL_085e:
		bool flag24 = !flag23;
		flag21 = flag3;
		gridCell3 = gridCell5;
		gridCell4 = gridCell6;
		if (!flag24)
		{
			goto IL_088f;
		}
		goto IL_0aa8;
		IL_088f:
		flag3 = (byte)((flag21 ? 1u : 0u) + 8u) != 0;
		TerrainType terrainType10 = gridCell5.<Terrain>k__BackingField;
		object obj8 = a_refType.m_sortingIndex - terrainType10.m_sortingIndex;
		bool flag25 = obj8 == null;
		flag2 = !flag25;
		gridCell3 = gridCell5;
		gridCell4 = gridCell6;
		goto IL_0aa8;
		IL_01be:
		TerrainType terrainType11 = a_cellUL.<Terrain>k__BackingField;
		if ((object)a_cellUL.<Terrain>k__BackingField != null && ((UnityEngine.Object)terrainType11).m_CachedPtr != (IntPtr)0 && CompareCellMask(a_cellUL.<Terrain>k__BackingField, a_refType))
		{
			flag3 = (byte)((flag3 ? 1u : 0u) + 2u) != 0;
			TerrainType terrainType12 = a_cellUL.<Terrain>k__BackingField;
			if (a_refType.m_sortingIndex < terrainType12.m_sortingIndex)
			{
				flag2 = true;
			}
		}
		TerrainType terrainType13 = gridCell.<Terrain>k__BackingField;
		if ((object)gridCell.<Terrain>k__BackingField != null && ((UnityEngine.Object)terrainType13).m_CachedPtr != (IntPtr)0 && CompareCellMask(gridCell.<Terrain>k__BackingField, a_refType))
		{
			flag3 = (byte)((flag3 ? 1u : 0u) + 4u) != 0;
			TerrainType terrainType14 = gridCell.<Terrain>k__BackingField;
			object obj9 = a_refType.m_sortingIndex - terrainType14.m_sortingIndex;
			bool flag26 = obj9 == null;
			flag2 = !flag26;
		}
		TerrainType terrainType15 = gridCell2.<Terrain>k__BackingField;
		bool flag27 = (object)gridCell2.<Terrain>k__BackingField == null;
		gridCell3 = gridCell2;
		gridCell4 = gridCell;
		if (!flag27)
		{
			bool flag28 = ((UnityEngine.Object)terrainType15).m_CachedPtr == (IntPtr)0;
			gridCell3 = gridCell2;
			gridCell4 = gridCell;
			if (!flag28)
			{
				flag23 = CompareCellMask(gridCell2.<Terrain>k__BackingField, a_refType);
				gridCell5 = gridCell2;
				gridCell6 = gridCell;
				goto IL_085e;
			}
		}
		goto IL_0aa8;
	}

	private void HandleOnCellUpdated(LevelData.Level a_level, int a_cellIndex)
	{
	}

	private bool HideTerrain(int a_index)
	{
		return false;
	}

	public TerrainVisuals()
	{
		Dictionary<object, AsyncOperationHandle<GameObject>> tileLookup = new Dictionary<object, AsyncOperationHandle<GameObject>>();
		m_tileLookup = tileLookup;
		base..ctor();
	}

	static TerrainVisuals()
	{
		Callback<GridManager.Grid> onGridPopulated = null;
		OnGridPopulated = onGridPopulated;
	}
}
