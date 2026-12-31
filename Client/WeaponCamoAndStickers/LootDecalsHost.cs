// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using Diz.Skinning;
using EFT.AssetsManager;
using EFT.Visual;
using System.Collections.Generic;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	// Decals from Overall screen are attached to character bones, but item icon and preview show loot model, which has no bones.
	// Loot model is almost always the same mesh as dressed one, just frozen in bind pose,
	// so we can restore bones from bind poses and put decals on them as usual
	public class LootDecalsHost : IDecalsHost
	{
		public const string DefaultBonePath = "Root_Joint/Base HumanPelvis";

		public readonly GameObject Root;
		public readonly Renderer LootRenderer;
		public readonly Dictionary<string, Transform> Bones;
		public readonly Transform MissingBone;

		private LootDecalsHost(Renderer lootRenderer, Vector3 offset, Quaternion rotation, Dictionary<string, Matrix4x4> bindPoses)
		{
			LootRenderer = lootRenderer;
			Root = new GameObject("LootDecalsHost");
			Root.transform.SetParent(lootRenderer.transform, worldPositionStays: false);
			Root.transform.localPosition = offset;
			Root.transform.localRotation = rotation;

			Bones = new(bindPoses.Count);
			foreach (var (path, bindPose) in bindPoses)
			{
				var boneToMesh = bindPose.inverse;
				var bone = new GameObject("Bone").transform;
				bone.SetParent(Root.transform, worldPositionStays: false);
				bone.localPosition = boneToMesh.GetColumn(3);
				bone.localRotation = boneToMesh.rotation;
				bone.localScale = boneToMesh.lossyScale;
				Bones[path] = bone;
			}

			// item doesnt know where this bone is, so hide decal instead of drawing it in a wrong place
			MissingBone = new GameObject("MissingBone").transform;
			MissingBone.SetParent(Root.transform, worldPositionStays: false);
			MissingBone.localScale = Vector3.zero;
		}

		public static bool TryCreate(DressItem dressItem, out LootDecalsHost host)
		{
			host = default;
			if (!dressItem.LootPrefab || !dressItem.DressPrefab)
			{
				return false;
			}

			var bindPoses = new Dictionary<string, Matrix4x4>();
			var dressBounds = new List<Bounds>();
			foreach (var skin in dressItem.DressPrefab.GetComponentsInChildren<Skin>(true))
			{
				var skinnedMeshRenderer = skin._skinnedMeshRenderer;
				if (!skinnedMeshRenderer || !skinnedMeshRenderer.sharedMesh || skin._bonePaths == null)
				{
					continue;
				}

				var mesh = skinnedMeshRenderer.sharedMesh;
				var meshBindPoses = mesh.bindposes;
				if (meshBindPoses == null || meshBindPoses.Length != skin._bonePaths.Length)
				{
					continue;
				}

				dressBounds.Add(mesh.bounds);
				for (var i = 0; i < meshBindPoses.Length; i++)
				{
					bindPoses.TryAdd(skin._bonePaths[i], meshBindPoses[i]);
				}
			}

			if (bindPoses.Count == 0)
			{
				return false;
			}

			foreach (var meshFilter in dressItem.LootPrefab.GetComponentsInChildren<MeshFilter>(true))
			{
				var mesh = meshFilter.sharedMesh;
				if (!mesh || !meshFilter.TryGetComponent<MeshRenderer>(out var renderer))
				{
					continue;
				}
				if (LootMeshOffsets.TryGetValue(mesh.name, out var offset))
				{
					host = new(renderer, offset.Position, offset.Rotation, bindPoses);
					return true;
				}
				if (HasSameBounds(mesh.bounds, dressBounds))
				{
					host = new(renderer, Vector3.zero, Quaternion.identity, bindPoses);
					return true;
				}
			}

			return false;
		}

		private static bool HasSameBounds(Bounds lootBounds, List<Bounds> dressBounds)
		{
			foreach (var bounds in dressBounds)
			{
				var center = lootBounds.center - bounds.center;
				var size = lootBounds.size - bounds.size;
				if (center.magnitude < 0.03f && size.magnitude < 0.08f)
				{
					return true;
				}
			}

			return false;
		}

		public Transform GetDecalRoot(string bone)
		{
			if (string.IsNullOrWhiteSpace(bone))
			{
				bone = DefaultBonePath;
			}

			return Bones.TryGetValue(bone, out var boneTransform) ? boneTransform : MissingBone;
		}

		public int GetGameObjectLayer()
		{
			return LootRenderer.gameObject.layer;
		}

		public (Vector3, float) GetBoundingSphere()
		{
			return (LootRenderer.bounds.center, 1);
		}

		// Some items (mostly backpacks) have loot mesh moved to the floor and rotated.
		// Meshes are not readable, so we cant find offset at runtime. Modded items are not in the list,
		// they get decals only if their loot mesh is in the same place as dressed one
		private static readonly Dictionary<string, (Vector3 Position, Quaternion Rotation)> LootMeshOffsets = new()
		{
			{ "AR_Shellback_Tactical_Banshee_lod0", (new(0f, 0f, 0f), new(0.7071f, 0f, 0f, 0.7071f)) },
			{ "BP_6SH118_Drop_lod0", (new(0f, -0.0952f, -1.0051f), new(0.7574f, 0f, 0f, 0.6529f)) },
			{ "BP_ANATactical_Beta_Drop_lod0", (new(0f, 0.0760f, -1.0409f), new(0.1159f, 0f, 0f, 0.9933f)) },
			{ "BP_BD_Mystery_Ranch_2Day_Drop_LOD0", (new(-0.0001f, -0.0055f, -1.0847f), new(0.0756f, 0f, 0f, 0.9971f)) },
			{ "BP_BD_Mystery_Ranch_Nice_Load_Sling_drop_LOD0", (new(0f, -0.1118f, -1.0627f), new(0.0536f, 0f, 0f, 0.9986f)) },
			{ "BP_BD_TT_MODULAR_PACK_45_PLUS_Drop_LOD0", (new(0f, -0.2530f, -1.0882f), new(-0.0002f, 0f, -0.0002f, 1.0000f)) },
			{ "BP_Backpack_Pillbox_Drop_lod0", (new(0f, -0.0168f, -1.0561f), new(0.0677f, 0f, 0f, 0.9977f)) },
			{ "BP_Baselard_Drop_lod0", (new(0f, -0.0801f, -1.1004f), new(0.0495f, 0f, 0f, 0.9988f)) },
			{ "BP_Baul_VKBO_Drop_lod00", (new(0f, -0.1831f, -0.9714f), new(0.0311f, 0f, 0f, 0.9995f)) },
			{ "BP_Blackjack50_Drop_lod0", (new(0f, -0.2680f, -1.0268f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_CamelBak_Tri_Zip_Drop_lod0", (new(0f, -0.1691f, -1.0953f), new(0.0208f, 0f, 0f, 0.9998f)) },
			{ "BP_Dragon_Egg_MK_II_Drop_lod0", (new(0f, -0.2458f, -0.9602f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_F4_TERMINATOR_Drop_lod0", (new(0f, -0.2567f, -0.9935f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_F5_SWITCHBLADE_Drop_lod0", (new(0f, -0.0760f, -1.1050f), new(0.0689f, 0f, 0f, 0.9976f)) },
			{ "BP_G2_Gunslinger_II_Pack_Drop_lod0", (new(-0.0007f, -0.1631f, -1.0835f), new(0.0399f, 0.0002f, 0.0002f, 0.9992f)) },
			{ "BP_Gorka_Drop_LOD0", (new(-0.7351f, -0.4107f, -0.9675f), new(-0.1012f, 0.2955f, -0.0762f, 0.9469f)) },
			{ "BP_Gr99T20_Drop_LOD0", (new(0f, -0.2295f, -1.0034f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_Gr99_T30_Drop_LOD0", (new(0.0007f, -0.0509f, -1.0451f), new(0.0698f, 0f, 0f, 0.9976f)) },
			{ "BP_LBT1476A_Drop_LOD0", (new(0f, -0.2023f, -1.0409f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_Load_Baselard_Drop_lod0", (new(0f, -0.1617f, -0.8862f), new(0.0340f, 0f, 0f, 0.9994f)) },
			{ "BP_Max_Fuchs_Drop_lod00", (new(0.4535f, -0.0665f, -1.0500f), new(0.0531f, -0.1899f, -0.0103f, 0.9803f)) },
			{ "BP_MedPack_Drop_lod0", (new(0f, -0.0546f, -1.0587f), new(0.0539f, 0f, 0f, 0.9985f)) },
			{ "BP_Mystery Ranch_Terraframe_Drop_LOD0", (new(0f, -0.1915f, -0.9966f), new(0.0430f, 0f, 0f, 0.9991f)) },
			{ "BP_Mystery Ranch_Terraframe_Xmass_Drop_LOD0", (new(0f, -0.1916f, -0.9966f), new(0.0429f, 0f, 0f, 0.9991f)) },
			{ "BP_Mystery_Ranch_SATL_Drop_lod0", (new(0f, -0.2649f, -0.8766f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_Mystery_Ranch_boss3_Drop_LOD0", (new(0f, -0.0421f, -1.0306f), new(0.0538f, 0f, 0f, 0.9985f)) },
			{ "BP_Oakley_Mechanism_Drop_lod0", (new(0f, -0.1548f, -1.0710f), new(0.0182f, 0f, 0f, 0.9998f)) },
			{ "BP_Paratus_3_Day_Drop_lod0", (new(0f, -0.2018f, -1.0620f), new(0.0173f, 0f, 0f, 0.9999f)) },
			{ "BP_Piligrimm_Drop_lod0", (new(0f, -0.2559f, -0.9697f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_Redfox_Transfer_Drop_lod0", (new(0f, -0.2166f, -1.0959f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_SSO_Drop_lod0", (new(0f, -0.0648f, -1.0463f), new(0.0755f, 0f, 0f, 0.9971f)) },
			{ "BP_TT_Trooper_35_Drop_lod0", (new(-0.0006f, -0.1650f, -1.0325f), new(0.0248f, 0f, 0f, 0.9997f)) },
			{ "BP_Tactical_RUSH100_Drop_LOD0", (new(-0.0175f, -0.1509f, -0.9972f), new(0.0580f, 0.0054f, 0.0011f, 0.9983f)) },
			{ "BP_Tactical_backpack_Drop_lod0", (new(0.0564f, -0.3051f, -0.8264f), new(-0.0520f, -0.0434f, 0.0465f, 0.9966f)) },
			{ "BP_Takedown_sling_Drop_lod0", (new(0.7416f, -0.0567f, -0.6958f), new(0.0538f, -0.2991f, 0.0370f, 0.9520f)) },
			{ "BP_Tehinkom_PATROL_Drop_lod0", (new(0.0555f, 0.0998f, -1.0078f), new(0.1345f, -0.0210f, 0.0071f, 0.9907f)) },
			{ "BP_Vertx_Ready_Pack_Drop_LOD0", (new(0.0007f, -0.2543f, 0.4375f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_WarTech_Drop_lod0", (new(0f, -0.2112f, -1.0630f), new(0f, 0f, 0f, 1.0000f)) },
			{ "BP_daypack_Drop_lod0", (new(0f, -0.1895f, -1.0452f), new(0.0001f, 0f, 0.0001f, 1.0000f)) },
			{ "BP_forward_Drop_lod0", (new(0.7846f, -0.4832f, -0.6965f), new(-0.1309f, -0.3156f, 0.0471f, 0.9386f)) },
			{ "BP_med_bag_Drop_LOD0", (new(0.6567f, -0.4140f, -0.7947f), new(-0.0779f, -0.2993f, -0.0792f, 0.9477f)) },
			{ "Backpack_Camelbak_TRI_ZIP_Drop_LOD0", (new(-0.0006f, -0.1932f, -1.0748f), new(0.0003f, 0f, -0.0002f, 1.0000f)) },
			{ "Item_facecover_minotaur_LOD0", (new(0f, 0.0396f, -1.7167f), new(0f, 0f, 0f, 1.0000f)) },
		};
	}
}
