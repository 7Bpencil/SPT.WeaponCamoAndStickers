// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Collections.Generic;
using RuntimeHandle;
using UnityEngine;
using UnityEditor;

public class TransformHandleMeshBaker
{
    [MenuItem("Tools/Weapon Camo And Stickers/Generate Meshes")]
    private static void Generate()
    {
        var plane                   = MeshUtils.CreateBox(0.02f, 0.25f, 0.25f);
        var arm                     = MeshUtils.CreateCone(2f, .02f, .02f, 8, 1);
        var scaleAxisTip            = MeshUtils.CreateBox(.25f, .25f, .25f);
        var positionAxisTip         = MeshUtils.CreateCone(.4f, .2f, .0f, 8, 1);
        var rotationAxis            = MeshUtils.CreateTorus(2f, .04f, 32, 6);
        var scaleGlobal             = MeshUtils.CreateTorus(2.4f, .04f, 32, 6);

        AssetDatabase.CreateAsset(plane,                   "Assets/WeaponCamoAndStickers/Meshes/plane.mesh");
        AssetDatabase.CreateAsset(arm,                     "Assets/WeaponCamoAndStickers/Meshes/arm.mesh");
        AssetDatabase.CreateAsset(scaleAxisTip,            "Assets/WeaponCamoAndStickers/Meshes/scaleAxisTip.mesh");
        AssetDatabase.CreateAsset(positionAxisTip,         "Assets/WeaponCamoAndStickers/Meshes/positionAxisTip.mesh");
        AssetDatabase.CreateAsset(rotationAxis,            "Assets/WeaponCamoAndStickers/Meshes/rotationAxis.mesh");
        AssetDatabase.CreateAsset(scaleGlobal,             "Assets/WeaponCamoAndStickers/Meshes/scaleGlobal.mesh");

        AssetDatabase.SaveAssets();
    }
}
