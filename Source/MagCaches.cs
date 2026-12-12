using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Redline;

internal static class MagCaches
{
    private static readonly Dictionary<(int MaterialId, int ShaderId), Material> litMaterials = new();
    private static Shader cachedLitShader;

    public static void Clear()
    {
        foreach (var material in litMaterials.Values)
            if (material) Object.Destroy(material);
        litMaterials.Clear();
        cachedLitShader = null;
    }
    public static bool TrySpawn(Items.itemlist ammo, int count, Vector3 position, Transform parent, Action<string> log)
    {
        var item = InventoryManager.getItem(ammo);
        if (!item)
        {
            log($"mag cache skipped: item catalog has no entry for {ammo}");
            return false;
        }

        var drop = new GameObject("REDLINE Mag Cache");
        drop.SetActive(false);
        try
        {
            int layer = LayerMask.NameToLayer("Interactables");
            drop.layer = layer >= 0 ? layer : 19;
            drop.transform.SetParent(parent, true);
            drop.transform.position = position;
            var collider = drop.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(6.4f, 6.4f);
            var prompt = new GameObject("Prompt").transform;
            prompt.SetParent(drop.transform, false);
            prompt.localPosition = Battlefield.Up * 0.8f;

            var interaction = drop.AddComponent<Interaction>();
            interaction.type = Interaction.interType.take;
            interaction.anyAngle = true;
            interaction.pointOfInterest = prompt;
            interaction.onTriggeredEvent = new UnityEvent();
            drop.AddComponent<UniqueId>().id = "redline.mag." + Guid.NewGuid().ToString("N");
            var pickup = drop.AddComponent<ItemPickup>();
            pickup.inter = interaction;
            pickup._item = item;
            pickup._itemEnum = ammo;
            pickup.count = count;
            pickup.firstObserved = true; // Keep the cache quantity when the game first examines it.
            pickup.pauseGame = true;
            pickup.focusCamera = true;
            pickup.showItemView = true;
            pickup.message = string.Empty;
            pickup._dialogue = DialoguerDialogues.Pickup_dialogue;
            pickup._dialogueLong = DialoguerDialogues.Pickup_dialogue_long;
            pickup._cannotDialogue = DialoguerDialogues.Pickup_cantCarry;
            pickup._nospaceDialogue = DialoguerDialogues.Pickup_noSlots;
            pickup.onPickup = new UnityEvent();
            drop.AddComponent<ItemPickupName>();

            var model = AddVisual(drop.transform, item, parent, out string shaderNote);
            if (!model)
            {
                log($"mag cache skipped: item catalog has no visual for {ammo}");
                Object.Destroy(drop);
                return false;
            }
            drop.SetActive(true);
            SettleVisual(model, position);
            pickup.count = count;
            pickup.firstObserved = true;
            log($"mag cache ammo={ammo} rounds={count} spot={Battlefield.Format(position)} source=catalog shader={shaderNote}");
            return true;
        }
        catch
        {
            drop.SetActive(false);
            Object.Destroy(drop);
            throw;
        }
    }

    private static Transform AddVisual(Transform parent, AnItem item, Transform worldScope, out string shaderNote)
    {
        shaderNote = "sprite";
        if (item.Image3D)
        {
            var model = Object.Instantiate(item.Image3D, parent, false);
            model.name = "Model3D";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(-90f, 0f, -31f);
            foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true))
                Object.DestroyImmediate(script);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var collider in model.GetComponentsInChildren<Collider2D>(true))
                collider.enabled = false;
            // Put the visual mesh on the world Default layer so room lights and flashlight illuminate it,
            // while the root GameObject stays on Interactables for pickup prompts.
            foreach (var part in model.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = 0;
            shaderNote = ApplyWorldLighting(model, worldScope);
            model.SetActive(true);
            return model.transform;
        }
        var sprite = item.worldSprite ? item.worldSprite : item.Image;
        if (!sprite)
            return null;
        var visual = new GameObject("Model3D") { layer = 0 };
        visual.transform.SetParent(parent, false);
        visual.AddComponent<SpriteRenderer>().sprite = sprite;
        return visual.transform;
    }

    private static string ApplyWorldLighting(GameObject model, Transform worldScope)
    {
        var litShader = FindLitWorldShader(worldScope);
        string note = litShader ? litShader.name : "original";
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (!litShader)
                continue;
            var originals = renderer.sharedMaterials;
            if (originals == null || originals.Length == 0)
                continue;
            var updated = new Material[originals.Length];
            bool changed = false;
            for (int i = 0; i < originals.Length; i++)
            {
                var source = originals[i];
                if (!source)
                    continue;
                updated[i] = GetLitMaterial(source, litShader);
                if (updated[i] != source)
                {
                    if (!changed)
                        note = $"{source.shader?.name ?? "none"}->{litShader.name}";
                    changed = true;
                }
            }
            if (changed)
                renderer.sharedMaterials = updated;
        }
        return note;
    }

    private static Material GetLitMaterial(Material source, Shader litShader)
    {
        var key = (source.GetInstanceID(), litShader.GetInstanceID());
        if (litMaterials.TryGetValue(key, out var cached) && cached)
            return cached;
        var material = new Material(litShader) { name = "REDLINE Lit " + source.name };
        if (source.HasProperty("_MainTex"))
        {
            material.mainTexture = source.mainTexture;
            material.mainTextureScale = source.mainTextureScale;
            material.mainTextureOffset = source.mainTextureOffset;
        }
        if (source.HasProperty("_Color") && material.HasProperty("_Color"))
            material.color = source.color;
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_SpecularHighlights"))
            material.SetFloat("_SpecularHighlights", 0f);
        if (material.HasProperty("_GlossyReflections"))
            material.SetFloat("_GlossyReflections", 0f);
        if (material.HasProperty("_EmissionColor"))
            material.SetColor("_EmissionColor", Color.black);
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        material.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        material.DisableKeyword("_EMISSION");
        litMaterials[key] = material;
        return material;
    }

    private static Shader FindLitWorldShader(Transform worldScope)
    {
        if (cachedLitShader && cachedLitShader.isSupported)
            return cachedLitShader;
        // Prefer pure Lambert diffuse shaders (no skybox/environment reflection washout in dark rooms).
        foreach (string name in new[] { "Legacy Shaders/Diffuse", "Mobile/Diffuse" })
        {
            var shader = Shader.Find(name);
            if (shader && shader.isSupported)
                return cachedLitShader = shader;
        }
        var loaded = Resources.FindObjectsOfTypeAll<Shader>();
        foreach (string name in new[] { "Legacy Shaders/Diffuse", "Mobile/Diffuse" })
            foreach (var shader in loaded)
                if (shader && shader.isSupported && shader.name == name)
                    return cachedLitShader = shader;
        Transform root = PlayerState.currentRoom && PlayerState.currentRoom.chunk
            ? PlayerState.currentRoom.chunk.transform : worldScope;
        if (root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                var mat = renderer.sharedMaterial;
                var shader = mat ? mat.shader : null;
                if (IsLitWorldShader(shader))
                    return cachedLitShader = shader;
            }
        }
        var standard = Shader.Find("Standard");
        return standard && standard.isSupported ? (cachedLitShader = standard) : null;
    }

    private static bool IsLitWorldShader(Shader shader)
    {
        if (!shader || !shader.isSupported)
            return false;
        string name = shader.name;
        if (string.IsNullOrEmpty(name))
            return false;
        return name.IndexOf("Unlit", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("UI", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("GUI", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Hidden", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Skybox", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Decal", StringComparison.OrdinalIgnoreCase) < 0;
    }

    private static void SettleVisual(Transform model, Vector3 floor)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(false);
        if (renderers.Length == 0)
            return;
        Bounds bounds = Measure();
        var size = bounds.size;
        if (size.x < size.z && size.x <= size.y)
            model.rotation = Quaternion.AngleAxis(90f, Vector3.up) * model.rotation;
        else if (size.y < size.z && size.y < size.x)
            model.rotation = Quaternion.AngleAxis(90f, Vector3.right) * model.rotation;
        float width = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        if (width > 0.01f)
            model.localScale *= 1.25f / width;
        bounds = Measure();
        model.position += floor - new Vector3(bounds.center.x, bounds.center.y, bounds.max.z);

        Bounds Measure()
        {
            var combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                combined.Encapsulate(renderers[i].bounds);
            return combined;
        }
    }
}
