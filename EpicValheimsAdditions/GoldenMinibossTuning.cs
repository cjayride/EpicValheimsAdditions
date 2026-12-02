using System;
using HarmonyLib;
using UnityEngine;

namespace EpicValheimsAdditions;

internal static class GoldenMinibossTuning
{
	internal static float AuraIntensity = 0.35f;
	internal static int GreydwarfTrophyCost = 10;
	internal static int TrollTrophyCost = 6;
	internal static int WraithTrophyCost = 8;

	internal static void ApplyFromConfig(EVAConfiguration config)
	{
		if (config == null)
		{
			return;
		}

		AuraIntensity = Mathf.Clamp(config.GoldenAuraIntensity, 0.05f, 1f);
		GreydwarfTrophyCost = Mathf.Max(1, config.GoldenGreydwarfTrophyCost);
		TrollTrophyCost = Mathf.Max(1, config.GoldenTrollTrophyCost);
		WraithTrophyCost = Mathf.Max(1, config.GoldenWraithTrophyCost);
	}

	internal static void ApplyToPrefabs()
	{
		DimAura("Golden_Greydwarf_Miniboss");
		DimAura("Golden_Troll_Miniboss");
		DimAura("Golden_Wraith_Miniboss");
		SetAltarCost("StaminaGreydwarf", GreydwarfTrophyCost);
		SetAltarCost("StaminaTroll", TrollTrophyCost);
		SetAltarCost("StaminaWraith", WraithTrophyCost);
		BindBossAltar("SvartalfrQueenAltar_New", "CursedEffigy", 1);
		BindBossAltar("BlazingDamnedOneAltar", "FenrirsHeart", 1);
		BindBossAltar("JotunnAltar", "YmirsSoulEssence", 1);
	}

	internal static int TrophyCostForBoss(GameObject bossPrefab)
	{
		if (bossPrefab == null)
		{
			return 0;
		}

		string name = bossPrefab.name;
		if (name == "Golden_Greydwarf_Miniboss")
		{
			return GreydwarfTrophyCost;
		}

		if (name == "Golden_Troll_Miniboss")
		{
			return TrollTrophyCost;
		}

		if (name == "Golden_Wraith_Miniboss")
		{
			return WraithTrophyCost;
		}

		return 0;
	}

	private static void SetAltarCost(string prefabName, int amount)
	{
		GameObject prefab = PrefabManagerGet(prefabName);
		if (prefab == null)
		{
			return;
		}

		OfferingBowl[] bowls = prefab.GetComponentsInChildren<OfferingBowl>(true);
		for (int i = 0; i < bowls.Length; i++)
		{
			bowls[i].m_bossItems = amount;
		}
	}

	private static void BindBossAltar(string altarPrefab, string itemPrefab, int amount)
	{
		GameObject altar = PrefabManagerGet(altarPrefab);
		if (altar == null)
		{
			return;
		}

		ItemDrop item = GetItemDrop(itemPrefab);
		OfferingBowl[] bowls = altar.GetComponentsInChildren<OfferingBowl>(true);
		for (int i = 0; i < bowls.Length; i++)
		{
			if (item != null)
			{
				bowls[i].m_bossItem = item;
			}

			if (amount > 0)
			{
				bowls[i].m_bossItems = amount;
			}
		}
	}

	private static ItemDrop GetItemDrop(string prefabName)
	{
		GameObject prefab = PrefabManagerGet(prefabName);
		return prefab == null ? null : prefab.GetComponent<ItemDrop>();
	}

	private static bool TryGetOffering(OfferingBowl bowl, out ItemDrop item, out int cost)
	{
		item = bowl.m_bossItem;
		cost = bowl.m_bossItems;
		if (item == null)
		{
			ResolveOfferingFromBoss(bowl.m_bossPrefab, out item, out int fallbackCost);
			if (cost <= 0)
			{
				cost = fallbackCost;
			}
		}

		if (cost <= 0)
		{
			cost = TrophyCostForBoss(bowl.m_bossPrefab);
		}

		if (cost <= 0)
		{
			cost = 1;
		}

		return item != null && item.m_itemData?.m_shared != null;
	}

	private static void ResolveOfferingFromBoss(GameObject bossPrefab, out ItemDrop item, out int cost)
	{
		item = null;
		cost = 1;
		if (bossPrefab == null)
		{
			return;
		}

		string name = PrefabBaseName(bossPrefab);
		if (name == "SvartalfarQueen")
		{
			item = GetItemDrop("CursedEffigy");
			return;
		}

		if (name == "HelDemon")
		{
			item = GetItemDrop("FenrirsHeart");
			return;
		}

		if (name == "Jotunn")
		{
			item = GetItemDrop("YmirsSoulEssence");
		}
	}

	private enum EvaBossAltarKind
	{
		None,
		Queen,
		HelDemon,
		Jotunn
	}

	private static EvaBossAltarKind GetBossAltarKind(Transform bowlTransform)
	{
		if (bowlTransform == null)
		{
			return EvaBossAltarKind.None;
		}

		Transform current = bowlTransform;
		while (current != null)
		{
			string name = current.name;
			if (name.IndexOf("SvartalfrQueen", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("SvartalfarQueen", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return EvaBossAltarKind.Queen;
			}

			if (name.IndexOf("BlazingDamnedOne", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return EvaBossAltarKind.HelDemon;
			}

			if (name.IndexOf("JotunnAltar", StringComparison.OrdinalIgnoreCase) >= 0
				|| (name.IndexOf("Jotunn", StringComparison.OrdinalIgnoreCase) >= 0
					&& name.IndexOf("vegvisir", StringComparison.OrdinalIgnoreCase) < 0))
			{
				return EvaBossAltarKind.Jotunn;
			}

			current = current.parent;
		}

		return EvaBossAltarKind.None;
	}

	internal static void EnsureBossAltarInstanceBindings(OfferingBowl bowl)
	{
		if (bowl == null)
		{
			return;
		}

		if (GoldenMinibossCooldown.IsGoldenMinibossPrefab(bowl.m_bossPrefab))
		{
			int cost = TrophyCostForBoss(bowl.m_bossPrefab);
			if (cost > 0)
			{
				bowl.m_bossItems = cost;
			}

			return;
		}

		EvaBossAltarKind kind = GetBossAltarKind(bowl.transform);
		if (kind == EvaBossAltarKind.None && bowl.m_bossPrefab != null)
		{
			string bossName = PrefabBaseName(bowl.m_bossPrefab);
			if (bossName == "SvartalfarQueen")
			{
				kind = EvaBossAltarKind.Queen;
			}
			else if (bossName == "HelDemon")
			{
				kind = EvaBossAltarKind.HelDemon;
			}
			else if (bossName == "Jotunn")
			{
				kind = EvaBossAltarKind.Jotunn;
			}
		}

		if (kind == EvaBossAltarKind.None)
		{
			return;
		}

		string bossPrefabName;
		string itemPrefabName;
		switch (kind)
		{
			case EvaBossAltarKind.Queen:
				bossPrefabName = "SvartalfarQueen";
				itemPrefabName = "CursedEffigy";
				break;
			case EvaBossAltarKind.HelDemon:
				bossPrefabName = "HelDemon";
				itemPrefabName = "FenrirsHeart";
				break;
			default:
				bossPrefabName = "Jotunn";
				itemPrefabName = "YmirsSoulEssence";
				break;
		}

		if (bowl.m_bossPrefab == null)
		{
			GameObject boss = PrefabManagerGet(bossPrefabName);
			if (boss != null)
			{
				bowl.m_bossPrefab = boss;
			}
		}

		if (bowl.m_bossItem == null)
		{
			ItemDrop item = GetItemDrop(itemPrefabName);
			if (item != null)
			{
				bowl.m_bossItem = item;
			}
		}

		if (bowl.m_bossItems <= 0)
		{
			bowl.m_bossItems = 1;
		}

		bowl.m_spawnPointClearingRadius = 0f;
	}

	private static bool IsEvaAltar(OfferingBowl bowl)
	{
		if (bowl == null)
		{
			return false;
		}

		if (GoldenMinibossCooldown.IsGoldenMinibossPrefab(bowl.m_bossPrefab))
		{
			return true;
		}

		if (GetBossAltarKind(bowl.transform) != EvaBossAltarKind.None)
		{
			return true;
		}

		if (bowl.m_bossPrefab == null)
		{
			return false;
		}

		string name = PrefabBaseName(bowl.m_bossPrefab);
		return name == "SvartalfarQueen" || name == "HelDemon" || name == "Jotunn";
	}

	private static string FormatOfferingLine(ItemDrop item, int cost)
	{
		string itemName = Localization.instance.Localize(item.m_itemData.m_shared.m_name);
		return $"\n<color=yellow>Offer: {cost}× {itemName}</color>";
	}

	private static void DimAura(string prefabName)
	{
		GameObject prefab = PrefabManagerGet(prefabName);
		if (prefab == null || AuraIntensity >= 0.999f)
		{
			return;
		}

		float intensity = AuraIntensity;
		Light[] lights = prefab.GetComponentsInChildren<Light>(true);
		for (int i = 0; i < lights.Length; i++)
		{
			lights[i].intensity *= intensity;
			lights[i].range *= Mathf.Lerp(0.65f, 1f, intensity);
		}

		ParticleSystem[] particles = prefab.GetComponentsInChildren<ParticleSystem>(true);
		for (int i = 0; i < particles.Length; i++)
		{
			ParticleSystem.MainModule main = particles[i].main;
			main.startColor = ScaleStartColor(main.startColor, intensity);
			ParticleSystem.EmissionModule emission = particles[i].emission;
			emission.rateOverTimeMultiplier *= intensity;
			emission.rateOverDistanceMultiplier *= intensity;
		}

		Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
		for (int i = 0; i < renderers.Length; i++)
		{
			Material[] materials = renderers[i].sharedMaterials;
			if (materials == null)
			{
				continue;
			}

			for (int m = 0; m < materials.Length; m++)
			{
				Material material = materials[m];
				if (material == null)
				{
					continue;
				}

				if (material.HasProperty("_EmissionColor"))
				{
					material.SetColor("_EmissionColor", material.GetColor("_EmissionColor") * intensity);
				}
			}
		}
	}

	private static ParticleSystem.MinMaxGradient ScaleStartColor(ParticleSystem.MinMaxGradient gradient, float intensity)
	{
		Color Scale(Color color)
		{
			color.a *= Mathf.Lerp(0.4f, 1f, intensity);
			color.r = Mathf.Lerp(color.r * 0.55f, color.r, intensity);
			color.g = Mathf.Lerp(color.g * 0.55f, color.g, intensity);
			color.b = Mathf.Lerp(color.b * 0.7f, color.b, intensity);
			return color;
		}

		switch (gradient.mode)
		{
			case ParticleSystemGradientMode.Color:
				gradient.color = Scale(gradient.color);
				break;
			case ParticleSystemGradientMode.TwoColors:
				gradient.colorMin = Scale(gradient.colorMin);
				gradient.colorMax = Scale(gradient.colorMax);
				break;
		}

		return gradient;
	}

	private static GameObject PrefabManagerGet(string name)
	{
		return Jotunn.Managers.PrefabManager.Instance.GetPrefab(name);
	}

	private static string PrefabBaseName(GameObject prefab)
	{
		string name = prefab.name;
		const string clone = "(Clone)";
		if (name.EndsWith(clone))
		{
			name = name.Substring(0, name.Length - clone.Length).TrimEnd();
		}

		return name;
	}

	[HarmonyPatch(typeof(OfferingBowl), "Awake")]
	private static class OfferingBowlAwakePatch
	{
		private static void Postfix(OfferingBowl __instance)
		{
			if (__instance == null)
			{
				return;
			}

			EnsureBossAltarInstanceBindings(__instance);
		}
	}

	[HarmonyPatch(typeof(OfferingBowl), "Start")]
	private static class OfferingBowlStartPatch
	{
		private static void Postfix(OfferingBowl __instance)
		{
			if (__instance == null)
			{
				return;
			}

			EnsureBossAltarInstanceBindings(__instance);

			if (GetBossAltarKind(__instance.transform) == EvaBossAltarKind.None)
			{
				return;
			}

			if (__instance.GetComponentInParent<ZNetView>() == null)
			{
				Core.Log.LogWarning(
					"EVA boss altar instance '" + __instance.gameObject.name
					+ "' has no ZNetView parent. Console-spawned altars may not summon on dedicated servers. Use a world vegvisir altar for a real test.");
			}
		}
	}

	[HarmonyPatch(typeof(OfferingBowl), nameof(OfferingBowl.UseItem))]
	private static class OfferingBowlUseItemPatch
	{
		private static void Prefix(OfferingBowl __instance)
		{
			EnsureBossAltarInstanceBindings(__instance);
		}

		private static void Postfix(OfferingBowl __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
		{
			if (__result || user == null || item == null || !__instance.m_useItemStands)
			{
				return;
			}

			if (GetBossAltarKind(__instance.transform) == EvaBossAltarKind.None)
			{
				return;
			}

			EnsureBossAltarInstanceBindings(__instance);
			if (__instance.m_bossItem == null
				|| item.m_shared.m_name != __instance.m_bossItem.m_itemData.m_shared.m_name)
			{
				return;
			}

			user.Message(MessageHud.MessageType.Center,
				"Place the offering on the altar stands first, then press E on the altar.");
		}
	}

	[HarmonyPatch(typeof(OfferingBowl), nameof(OfferingBowl.Interact))]
	private static class OfferingBowlInteractPatch
	{
		private static void Prefix(OfferingBowl __instance)
		{
			EnsureBossAltarInstanceBindings(__instance);
		}
	}

	[HarmonyPatch(typeof(OfferingBowl), nameof(OfferingBowl.GetHoverText))]
	private static class GetHoverTextPatch
	{
		private static void Postfix(OfferingBowl __instance, ref string __result)
		{
			if (!IsEvaAltar(__instance) || !TryGetOffering(__instance, out ItemDrop item, out int cost))
			{
				return;
			}

			string line = FormatOfferingLine(item, cost);
			if (!string.IsNullOrEmpty(__result) && __result.IndexOf(line, System.StringComparison.Ordinal) >= 0)
			{
				return;
			}

			__result = (__result ?? string.Empty) + line;
		}
	}
}
