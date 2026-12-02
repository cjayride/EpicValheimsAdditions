using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EpicValheimsAdditions;

internal static class EvaPrefabSafety
{
	private static readonly string[] PrefabsToSanitize =
	{
		"SvartalfarQueen",
		"SvartalfarQueen_Ragdoll",
		"SvartalfrQueenAltar_New",
		"Vegvisir_SvartalfrQueen",
		"SvarTentaRoot",
		"SvartalfarQueenGreatSword",
		"SvartalfarQueenBow",
		"SvartalfarQueenBowArrowStorm",
		"SvartalfarQueen_rootspawn",
		"bow_projectile_svar",
		"spawn_arrows_svartalfr",
		"HelDemon",
		"Blazing_ragdoll",
		"BlazingDamnedOneAltar",
		"Jotunn",
		"Jotunn_ragdoll",
		"JotunnAltar"
	};

	private static Shader creatureShader;
	private static Shader particleShader;
	private static Material bodyTemplate;
	private static Material jotunnTemplate;

	/// <summary>Slight less repeat on the giant body (reads less pinched head-on).</summary>
	private static readonly Vector2 JotunnMainTexScaleRelax = new Vector2(0.92f, 0.94f);

	private static readonly MethodInfo SpawnBossMethod =
		HarmonyLib.AccessTools.Method(typeof(OfferingBowl), "SpawnBoss");

	internal static void Apply()
	{
		CacheReplacementShaders();
		for (int i = 0; i < PrefabsToSanitize.Length; i++)
		{
			SanitizePrefabAsset(PrefabsToSanitize[i]);
		}

		BindAltarBoss("SvartalfrQueenAltar_New", "SvartalfarQueen");
		BindAltarBoss("BlazingDamnedOneAltar", "HelDemon");
		BindAltarBoss("JotunnAltar", "Jotunn");
	}

	private static void CacheReplacementShaders()
	{
		bodyTemplate = MaterialFromPrefab("Goblin")
			?? MaterialFromPrefab("Draugr")
			?? MaterialFromPrefab("Skeleton")
			?? MaterialFromPrefab("Greydwarf");
		jotunnTemplate = MaterialFromPrefab("Yagluth")
			?? MaterialFromPrefab("GoblinKing")
			?? MaterialFromPrefab("Troll")
			?? MaterialFromPrefab("StoneGolem")
			?? bodyTemplate;
		creatureShader = bodyTemplate != null
			? bodyTemplate.shader
			: (ShaderFromPrefab("Goblin") ?? Shader.Find("Custom/Player") ?? Shader.Find("Custom/Creature"));
		particleShader = ShaderFromPrefab("vfx_eikthyr_stomp")
			?? Shader.Find("Particles/Standard Unlit")
			?? Shader.Find("Legacy Shaders/Particles/Alpha Blended");
		if (particleShader == null)
		{
			particleShader = creatureShader;
		}
	}

	private static Material MaterialFromPrefab(string prefabName)
	{
		GameObject prefab = PrefabManagerGet(prefabName);
		if (prefab == null)
		{
			return null;
		}

		SkinnedMeshRenderer[] skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
		for (int i = 0; i < skinned.Length; i++)
		{
			Material material = skinned[i].sharedMaterial;
			if (material != null && material.shader != null && !IsBrokenShader(material.shader))
			{
				return material;
			}
		}

		return null;
	}

	private static Shader ShaderFromPrefab(string prefabName)
	{
		GameObject prefab = PrefabManagerGet(prefabName);
		if (prefab == null)
		{
			return null;
		}

		Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
		for (int i = 0; i < renderers.Length; i++)
		{
			Material material = renderers[i].sharedMaterial;
			if (material != null && material.shader != null && !IsBrokenShader(material.shader))
			{
				return material.shader;
			}
		}

		return null;
	}

	private static void SanitizePrefabAsset(string prefabName)
	{
		GameObject prefab = PrefabManagerGet(prefabName);
		if (prefab == null)
		{
			return;
		}

		int changed = SanitizeGameObjectTree(prefab, IsMainBossPrefab(prefabName));
		if (changed > 0)
		{
			Core.Log.LogInfo("Sanitized " + prefabName + " (visual repairs " + changed + ").");
		}
	}

	private static bool IsMainBossPrefab(string prefabName)
	{
		return prefabName == "SvartalfarQueen"
			|| prefabName == "HelDemon"
			|| prefabName == "Jotunn";
	}

	private static bool IsEvaBossInstance(GameObject root)
	{
		if (root == null)
		{
			return false;
		}

		string name = root.name;
		return name.IndexOf("SvartalfarQueen", StringComparison.Ordinal) >= 0
			|| name.IndexOf("HelDemon", StringComparison.Ordinal) >= 0
			|| (name.IndexOf("Jotunn", StringComparison.Ordinal) >= 0
				&& name.IndexOf("Altar", StringComparison.Ordinal) < 0
				&& name.IndexOf("vegvisir", StringComparison.OrdinalIgnoreCase) < 0);
	}

	internal static int SanitizeGameObjectTree(GameObject root, bool markBoss)
	{
		if (root == null)
		{
			return 0;
		}

		int shaders = RepairVisuals(root);
		StripUnsafeComponents(root);

		Humanoid humanoid = root.GetComponent<Humanoid>();
		if (humanoid != null)
		{
			if (markBoss)
			{
				humanoid.m_boss = true;
			}

			PruneAndSanitizeDefaultItems(humanoid);
		}

		return shaders;
	}

	private static void PruneAndSanitizeDefaultItems(Humanoid humanoid)
	{
		if (humanoid.m_defaultItems == null || humanoid.m_defaultItems.Length == 0)
		{
			return;
		}

		List<GameObject> kept = new List<GameObject>(humanoid.m_defaultItems.Length);
		for (int i = 0; i < humanoid.m_defaultItems.Length; i++)
		{
			GameObject itemPrefab = humanoid.m_defaultItems[i];
			if (itemPrefab == null)
			{
				continue;
			}

			SanitizeGameObjectTree(itemPrefab, markBoss: false);
			kept.Add(itemPrefab);
		}

		humanoid.m_defaultItems = kept.ToArray();
	}

	private static int RepairVisuals(GameObject prefab)
	{
		int changed = 0;
		ParticleSystem[] particles = prefab.GetComponentsInChildren<ParticleSystem>(true);
		for (int i = 0; i < particles.Length; i++)
		{
			particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			particles[i].gameObject.SetActive(false);
			changed++;
		}

		Light[] lights = prefab.GetComponentsInChildren<Light>(true);
		for (int i = 0; i < lights.Length; i++)
		{
			lights[i].enabled = false;
			changed++;
		}

		Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer renderer = renderers[i];
			if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
			{
				renderer.enabled = false;
				changed++;
				continue;
			}

			if (RemapRendererMaterials(prefab, renderer))
			{
				changed++;
			}

			renderer.enabled = true;
		}

		return changed;
	}

	private static bool RemapRendererMaterials(GameObject root, Renderer renderer)
	{
		Shader shader = renderer is ParticleSystemRenderer ? particleShader : creatureShader;
		if (shader == null)
		{
			return false;
		}

		Material[] shared = renderer.sharedMaterials;
		if (shared == null || shared.Length == 0)
		{
			return false;
		}

		bool anyBroken = false;
		for (int m = 0; m < shared.Length; m++)
		{
			if (shared[m] == null || IsBrokenShader(shared[m].shader))
			{
				anyBroken = true;
				break;
			}
		}

		bool jotunn = IsJotunnObject(root);
		bool forceRemap = jotunn && ShouldForceJotunnMaterialRemap(renderer);
		if (!anyBroken && !forceRemap)
		{
			return false;
		}

		Material template = jotunn && jotunnTemplate != null ? jotunnTemplate : bodyTemplate;
		Material[] instances = new Material[shared.Length];
		for (int m = 0; m < shared.Length; m++)
		{
			instances[m] = RebuildMaterial(shared[m], shader, template, jotunn);
		}

		renderer.sharedMaterials = instances;
		return true;
	}

	private static bool IsJotunnObject(GameObject root)
	{
		return root != null && root.name.IndexOf("Jotunn", StringComparison.Ordinal) >= 0;
	}

	private static bool ShouldForceJotunnMaterialRemap(Renderer renderer)
	{
		if (renderer is SkinnedMeshRenderer)
		{
			return true;
		}

		string meshName = renderer.gameObject.name;
		return meshName.IndexOf("body", StringComparison.OrdinalIgnoreCase) >= 0
			|| meshName.IndexOf("skin", StringComparison.OrdinalIgnoreCase) >= 0
			|| meshName.IndexOf("mesh", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static Material RebuildMaterial(Material source, Shader shader, Material template, bool flattenLighting)
	{
		Material rebuilt = template != null ? new Material(template) : new Material(shader);
		if (source == null)
		{
			return rebuilt;
		}

		if (flattenLighting)
		{
			ApplyJotunnAlbedo(source, rebuilt, template);
			FlattenGiantLighting(rebuilt);
		}
		else
		{
			CopyTexture(source, rebuilt, "_MainTex");
			CopyColor(source, rebuilt, "_Color");
		}

		if (!flattenLighting)
		{
			CopyTexture(source, rebuilt, "_BumpMap");
			CopyTexture(source, rebuilt, "_SkinBumpMap");
			CopyColor(source, rebuilt, "_EmissionColor");
		}

		rebuilt.name = source.name + "_eva";
		return rebuilt;
	}

	private static void ApplyJotunnAlbedo(Material source, Material dest, Material template)
	{
		CopyColor(source, dest, "_Color");
		if (!source.HasProperty("_MainTex") || !dest.HasProperty("_MainTex"))
		{
			return;
		}

		dest.SetTexture("_MainTex", source.GetTexture("_MainTex"));
		Vector2 scale = source.GetTextureScale("_MainTex");
		Vector2 offset = source.GetTextureOffset("_MainTex");
		if (scale.x <= 0.001f && scale.y <= 0.001f)
		{
			scale = Vector2.one;
		}

		scale = RelaxJotunnMainTexScale(scale);
		dest.SetTextureScale("_MainTex", scale);
		dest.SetTextureOffset("_MainTex", offset);
	}

	private static Vector2 RelaxJotunnMainTexScale(Vector2 sourceScale)
	{
		return new Vector2(
			Mathf.Max(0.15f, sourceScale.x * JotunnMainTexScaleRelax.x),
			Mathf.Max(0.15f, sourceScale.y * JotunnMainTexScaleRelax.y));
	}

	private static void FlattenGiantLighting(Material dest)
	{
		ClearTexture(dest, "_BumpMap");
		ClearTexture(dest, "_SkinBumpMap");
		ClearTexture(dest, "_DetailNormalMap");
		ClearTexture(dest, "_MetallicGlossMap");
		ClearTexture(dest, "_Cube");
		ClearTexture(dest, "_CubeTex");
		SetFloatIfPresent(dest, "_BumpScale", 0f);
		SetFloatIfPresent(dest, "_Glossiness", 0f);
		SetFloatIfPresent(dest, "_GlossMapScale", 0f);
		SetFloatIfPresent(dest, "_Metallic", 0f);
		SetFloatIfPresent(dest, "_Shininess", 0f);
		SetFloatIfPresent(dest, "_Fresnel", 0f);
		SetFloatIfPresent(dest, "_RimPower", 0f);
		SetFloatIfPresent(dest, "_RimIntensity", 0f);
		SetFloatIfPresent(dest, "_RimMin", 0f);
		SetFloatIfPresent(dest, "_Specular", 0f);
		SetColorIfPresent(dest, "_EmissionColor", Color.black);
		SetColorIfPresent(dest, "_EmisColor", Color.black);
		SetColorIfPresent(dest, "_SpecColor", Color.black);
	}

	private static void ClearTexture(Material dest, string property)
	{
		if (dest.HasProperty(property))
		{
			dest.SetTexture(property, null);
		}
	}

	private static void SetFloatIfPresent(Material dest, string property, float value)
	{
		if (dest.HasProperty(property))
		{
			dest.SetFloat(property, value);
		}
	}

	private static void SetColorIfPresent(Material dest, string property, Color value)
	{
		if (dest.HasProperty(property))
		{
			dest.SetColor(property, value);
		}
	}

	private static void CopyTexture(Material source, Material dest, string property)
	{
		if (!source.HasProperty(property) || !dest.HasProperty(property))
		{
			return;
		}

		dest.SetTexture(property, source.GetTexture(property));
		dest.SetTextureScale(property, source.GetTextureScale(property));
		dest.SetTextureOffset(property, source.GetTextureOffset(property));
	}

	private static void CopyColor(Material source, Material dest, string property)
	{
		if (source.HasProperty(property) && dest.HasProperty(property))
		{
			dest.SetColor(property, source.GetColor(property));
		}
	}

	private static bool IsBrokenShader(Shader shader)
	{
		if (shader == null || !shader.isSupported)
		{
			return true;
		}

		string name = shader.name;
		if (name.IndexOf("InternalError", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}

		if (name == "Standard" || name.StartsWith("Standard (", StringComparison.Ordinal))
		{
			return true;
		}

		if (name.StartsWith("Legacy ", StringComparison.Ordinal)
			|| name.StartsWith("Legacy/", StringComparison.Ordinal))
		{
			return true;
		}

		return false;
	}

	private static void StripUnsafeComponents(GameObject prefab)
	{
		Component[] components = prefab.GetComponentsInChildren<Component>(true);
		for (int i = 0; i < components.Length; i++)
		{
			Component component = components[i];
			if (component == null)
			{
				continue;
			}

			string typeName = component.GetType().FullName ?? string.Empty;
			if (typeName == "UnityEngine.Cloth"
				|| typeName.StartsWith("MagicaCloth", StringComparison.Ordinal)
				|| typeName.EndsWith("PlayerClothWindShelter", StringComparison.Ordinal))
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
		}
	}

	private static void BindAltarBoss(string altarPrefab, string bossPrefab)
	{
		GameObject altar = PrefabManagerGet(altarPrefab);
		GameObject boss = PrefabManagerGet(bossPrefab);
		if (altar == null || boss == null)
		{
			return;
		}

		OfferingBowl[] bowls = altar.GetComponentsInChildren<OfferingBowl>(true);
		for (int i = 0; i < bowls.Length; i++)
		{
			bowls[i].m_bossPrefab = boss;
			bowls[i].m_spawnPointClearingRadius = 0f;
		}
	}

	private static GameObject PrefabManagerGet(string name)
	{
		return Jotunn.Managers.PrefabManager.Instance.GetPrefab(name);
	}

	[HarmonyPatch(typeof(OfferingBowl), "InitiateSpawnBoss")]
	private static class InitiateSpawnBossPatch
	{
		private static bool Prefix(OfferingBowl __instance, Vector3 point, bool removeItemsFromInventory)
		{
			ZNetView nview = __instance.GetComponentInParent<ZNetView>();
			if (nview != null && nview.IsValid())
			{
				return true;
			}

			GoldenMinibossTuning.EnsureBossAltarInstanceBindings(__instance);
			if (__instance.m_bossPrefab == null)
			{
				Core.Log.LogError("EVA altar cannot spawn boss: missing m_bossPrefab.");
				return false;
			}

			Core.Log.LogWarning("EVA altar has no ZNetView (console-spawned piece). Running local boss spawn for testing.");
			if (SpawnBossMethod != null)
			{
				SpawnBossMethod.Invoke(__instance, new object[] { point });
			}

			return false;
		}
	}

	[HarmonyPatch(typeof(OfferingBowl), "DelayedSpawnBoss")]
	private static class DelayedSpawnBossPatch
	{
		private static bool Prefix(OfferingBowl __instance)
		{
			GoldenMinibossTuning.EnsureBossAltarInstanceBindings(__instance);
			if (__instance == null || __instance.m_bossPrefab != null)
			{
				return true;
			}

			Core.Log.LogError("Blocked boss spawn: altar '" + __instance.name + "' has no m_bossPrefab.");
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "Start")]
	private static class HumanoidStartPatch
	{
		private static void Prefix(Humanoid __instance)
		{
			if (__instance == null || __instance.IsPlayer())
			{
				return;
			}

			if (!IsEvaBossInstance(__instance.gameObject))
			{
				return;
			}

			SanitizeGameObjectTree(__instance.gameObject, markBoss: true);
		}
	}

	[HarmonyPatch(typeof(Character), "Awake")]
	private static class CharacterAwakePatch
	{
		private static void Prefix(Character __instance)
		{
			if (__instance == null || !IsEvaBossInstance(__instance.gameObject))
			{
				return;
			}

			SanitizeGameObjectTree(__instance.gameObject, markBoss: true);
		}
	}
}