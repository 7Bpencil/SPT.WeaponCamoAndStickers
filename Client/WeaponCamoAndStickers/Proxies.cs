// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using EFT;
using EFT.InventoryLogic;
using EFT.Visual;
using EFT.UI;
using EFT.UI.WeaponModding;
using SevenBoldPencil.Common;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	// I know that harmony can pass instance fields with three underscores,
	// but these proxies are more general solution and can be used everywhere

	public struct WeaponPreview_Proxy(WeaponPreview instance)
	{
		private static TypedFieldInfo<WeaponPreview, GameObject> __originalObject = new("_originalObject");
		private static TypedFieldInfo<WeaponPreview, Item> __currentItem = new("_currentItem");

		public GameObject _originalObject { get { return __originalObject.Get(instance); } set { __originalObject.Set(instance, value); } }
		public Item _currentItem { get { return __currentItem.Get(instance); } set { __currentItem.Set(instance, value); } }
	}

	public struct WeaponPrefab_Proxy(WeaponPrefab instance)
	{
		private static TypedFieldInfo<WeaponPrefab, Weapon> __weaponData = new("_weaponData");

		public Weapon _weaponData { get { return __weaponData.Get(instance); } set { __weaponData.Set(instance, value); } }
	}

	public struct Dress_Proxy(Dress instance)
	{
		private static TypedFieldInfo<Dress, PlayerBody> _PlayerBody = new("PlayerBody");

		public PlayerBody PlayerBody { get { return _PlayerBody.Get(instance); } set { _PlayerBody.Set(instance, value); } }
	}

	public struct CameraImage_Proxy(CameraImage instance)
	{
		private static TypedFieldInfo<CameraImage, RawImage> __rawImage = new("_rawImage");

		public RawImage _rawImage { get { return __rawImage.Get(instance); } set { __rawImage.Set(instance, value); } }
	}

	public struct MagazineInHandsVisualController_Proxy(MagazineInHandsVisualController instance)
	{
		private static TypedFieldInfo<MagazineInHandsVisualController, MagazineInHandsVisual> __magazineInHandsVisual = new("_magazineInHandsVisual");

		public MagazineInHandsVisual _magazineInHandsVisual { get { return __magazineInHandsVisual.Get(instance); } set { __magazineInHandsVisual.Set(instance, value); } }
	}
}
