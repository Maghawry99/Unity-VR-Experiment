using System;
using System.Collections.Generic;
using UnityEngine;

public class KeyTechniqueCycler : MonoBehaviour
{
    [Header("Key Setup")]
    public GameObject[] keys;

    [Header("Technique Definitions")]
    [Tooltip("One entry per enum value (Bailey, SIBM, etc).  Ensure 'Bailey' is spelled exactly.")]
    public List<TechniqueDefinition> techniques = new List<TechniqueDefinition>();

    // cache each key’s original material
    private Material[] originalMaterials;
    private int activeKeyIndex = -1;
    private int activeTechIndex = -1;

    void Awake()
    {
        // 1) Cache original materials
        originalMaterials = new Material[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            var rend = keys[i].GetComponent<MeshRenderer>();
            originalMaterials[i] = rend != null ? rend.sharedMaterial : null;
        }

        // 2) Make sure *all* quads/controllers are off at start
        ClearTechnique();
    }

    /// <summary>
    /// Fully disable *everything*: all quads & controllers and restore materials.
    /// Call this before every new ApplyTechnique to start from a blank slate.
    /// </summary>
    public void ClearTechnique()
    {
        // reset pointers so DisableTechniqueOnKey() will do nothing
        activeKeyIndex = -1;
        activeTechIndex = -1;

        // 1) turn off *all* quads & controllers
        foreach (var def in techniques)
        {
            if (def.quads != null)
                foreach (var q in def.quads) if (q) q.SetActive(false);

            if (def.controllers != null)
                foreach (var ctrl in def.controllers) if (ctrl) ctrl.enabled = false;
        }

        // 2) restore every key’s original material
        for (int i = 0; i < keys.Length; i++)
        {
            var rend = keys[i].GetComponent<MeshRenderer>();
            if (rend != null && originalMaterials[i] != null)
                rend.material = originalMaterials[i];
        }
    }

    /// <summary>
    /// Disable any previous technique and enable exactly this one on keyIdx.
    /// </summary>
    public void ApplyTechnique(TrialFlow.Technique techEnum, int keyIdx)
    {
        // 1) Wipe any old technique (extra safe)
        ClearTechnique();

        // 2) If Control, do nothing else
      //  if (techEnum == TrialFlow.Technique.Control)
       // {
         //   Debug.Log("[Cycler] Control → no overlay");
           // return;
        //}

        // 3) Find the matching definition
        activeTechIndex = techniques.FindIndex(td =>
            string.Equals(td.name, techEnum.ToString(), StringComparison.OrdinalIgnoreCase));
        if (activeTechIndex < 0)
        {
            Debug.LogError($"[Cycler] TechniqueDefinition '{techEnum}' not found!");
            return;
        }

        // 4) Enable it on the given key
        activeKeyIndex = keyIdx;
        EnableTechniqueOnKey(activeKeyIndex, activeTechIndex);

        Debug.Log($"[Cycler] Applied '{techEnum}' to key '{keys[keyIdx].name}'.");
    }

    private void EnableTechniqueOnKey(int keyIdx, int techIdx)
    {
        var def = techniques[techIdx];
        var key = keys[keyIdx];
        var rend = key.GetComponent<MeshRenderer>();

        // apply material or override texture
        if (def.techniqueMaterial != null)
            rend.material = new Material(def.techniqueMaterial);
        else if (def.overrideTexture != null)
        {
            var mpb = new MaterialPropertyBlock();
            rend.GetPropertyBlock(mpb);
            mpb.SetTexture("_MainTex", def.overrideTexture);
            rend.SetPropertyBlock(mpb);
        }

        // enable controllers
        if (def.controllers != null)
            foreach (var ctrl in def.controllers) if (ctrl) ctrl.enabled = true;

        // enable quads
        if (def.quads != null)
            foreach (var q in def.quads) if (q) q.SetActive(true);
    }

    [Serializable]
    public class TechniqueDefinition
    {
        public string name;
        public MonoBehaviour[] controllers;
        public Material techniqueMaterial;
        public Texture2D overrideTexture;
        public GameObject[] quads;
    }
}
