using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public static class RefineCorridorParticles
{
    const string Root = "Assets/MichelleRamirez_2doParcial/";
    static Material smoke, flame, ember;

    [MenuItem("Tools/Efectos/Mejorar partículas del pasillo")]
    public static void Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Ejecutar fuera de Play.");
        var systems = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        var fire = systems.Single(p => p.name == "Smoke Particle (1)");
        var sparks = systems.Where(p => p.name == "Particle System" || p.name == "Particle System (1)").ToArray();
        var fog = systems.Where(p => p.name == "Smoke Particle" || p.name == "Smoke Particle (2)").ToArray();
        BuildMaterials();
        UpdatePrefab("Smoke Particle.prefab", p => ConfigureSmoke(p));
        UpdatePrefab("Particle System.prefab", p => ConfigureSparks(p, false));
        foreach (var p in fog) { Record(p); ConfigureSmoke(p); SaveOverrides(p); }
        foreach (var p in sparks) { Record(p); ConfigureSparks(p, false); SaveOverrides(p); }
        Record(fire);
        ConfigureFire(fire);
        SaveOverrides(fire);
        var plume = Child(fire, "Humo suave");
        ConfigureSmoke(plume);
        plume.transform.localPosition = new Vector3(0,0,.35f);
        var embers = Child(fire, "Brasas");
        ConfigureSparks(embers, true);
        var scene = fire.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        foreach (var p in systems.Where(p => p.transform.parent == null || p.transform.parent.GetComponent<ParticleSystem>() == null))
            p.Simulate(3, true, true, true);
        Debug.Log("Partículas: llamas, humo y brasas separados; chispas cortas con gravedad y desvanecimiento.");
    }

    static void Record(ParticleSystem p)
    {
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Undo.RecordObjects(new UnityEngine.Object[] { p, p.transform, p.GetComponent<ParticleSystemRenderer>() }, "Mejorar partículas");
    }

    static void SaveOverrides(ParticleSystem p)
    {
        PrefabUtility.RecordPrefabInstancePropertyModifications(p);
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.GetComponent<ParticleSystemRenderer>());
    }

    static void UpdatePrefab(string name, Action<ParticleSystem> configure)
    {
        var root = PrefabUtility.LoadPrefabContents(Root + name);
        try { configure(root.GetComponent<ParticleSystem>()); PrefabUtility.SaveAsPrefabAsset(root, Root + name); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static ParticleSystem Child(ParticleSystem parent, string name)
    {
        var existing = parent.transform.Find(name);
        if (existing != null) { var p = existing.GetComponent<ParticleSystem>(); Record(p); return p; }
        var child = new GameObject(name, typeof(ParticleSystem));
        Undo.RegisterCreatedObjectUndo(child, "Añadir capa de partículas");
        child.transform.SetParent(parent.transform, false);
        return child.GetComponent<ParticleSystem>();
    }

    static void Common(ParticleSystem p, Material material, int max)
    {
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.duration = 3;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = max;
        main.startColor = Color.white;
        main.startSize3D = false;
        main.startRotation3D = false;
        main.gravityModifier = 0;
        var emission = p.emission;
        emission.enabled = true;
        emission.SetBursts(new ParticleSystem.Burst[0]);
        var shape = p.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.scale = Vector3.one;
        shape.position = Vector3.zero;
        shape.rotation = Vector3.zero;
        shape.length = 0;
        var velocity = p.velocityOverLifetime; velocity.enabled = false;
        var force = p.forceOverLifetime; force.enabled = false;
        var trails = p.trails; trails.enabled = false;
        var sheet = p.textureSheetAnimation; sheet.enabled = false;
        var rotation = p.rotationOverLifetime; rotation.enabled = false;
        var collision = p.collision; collision.enabled = false;
        var renderer = p.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortMode = ParticleSystemSortMode.Distance;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.maxParticleSize = .5f;
    }

    static Gradient Colors(Color a, Color b, Color c, float peak)
    {
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(a,0), new GradientColorKey(b,.4f), new GradientColorKey(c,1) },
            new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(peak,.12f), new GradientAlphaKey(peak*.65f,.6f), new GradientAlphaKey(0,1) });
        return gradient;
    }

    static void ConfigureFire(ParticleSystem p)
    {
        Common(p, flame, 90);
        p.transform.rotation = Quaternion.Euler(-90,0,0);
        var main = p.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.7f,1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f,1.6f);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(.45f,.75f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(1.0f,1.65f);
        main.startSizeZ = 1;
        main.startRotation = new ParticleSystem.MinMaxCurve(-.18f,.18f);
        var emission = p.emission; emission.rateOverTime = 34;
        var shape = p.shape; shape.radius = .18f; shape.angle = 10;
        var color = p.colorOverLifetime; color.enabled = true;
        color.color = Colors(new Color(5,2.7f,.55f),new Color(3.2f,.65f,.06f),new Color(.4f,.035f,.005f),.8f);
        var size = p.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.25f,1),new Keyframe(1,.05f)));
        var noise = p.noise; noise.enabled = true; noise.strength = .12f; noise.frequency = 1.4f; noise.scrollSpeed = .7f; noise.damping = true;
    }

    static void ConfigureSmoke(ParticleSystem p)
    {
        Common(p, smoke, 70);
        if (p.transform.parent == null || p.transform.parent.GetComponent<ParticleSystem>() == null)
            p.transform.rotation = Quaternion.Euler(-90,0,0);
        var main = p.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f,3.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.28f,.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(.35f,.65f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
        var emission = p.emission; emission.rateOverTime = 7;
        var shape = p.shape; shape.radius = .25f; shape.angle = 12;
        var color = p.colorOverLifetime; color.enabled = true;
        color.color = Colors(new Color(.38f,.34f,.30f),new Color(.3f,.31f,.33f),new Color(.22f,.24f,.28f),.3f);
        var size = p.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.45f,1,2.4f));
        var rotation = p.rotationOverLifetime; rotation.enabled = true; rotation.z = new ParticleSystem.MinMaxCurve(-.25f,.25f);
        var noise = p.noise; noise.enabled = true; noise.strength = .17f; noise.frequency = .65f; noise.scrollSpeed = .2f; noise.damping = true;
    }

    static void ConfigureSparks(ParticleSystem p, bool rising)
    {
        Common(p, ember, 90);
        var main = p.main;
        main.prewarm = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.45f,1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(rising?.7f:.5f,rising?1.7f:1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(.012f,.027f);
        main.gravityModifier = rising?.08f:.65f;
        var emission = p.emission; emission.rateOverTime = rising?8:5;
        if (!rising) emission.SetBursts(new[] { new ParticleSystem.Burst(.15f, (short)7, (short)14, 3, .75f) });
        var shape = p.shape; shape.radius = rising?.18f:.025f; shape.angle = rising?18:28;
        if (!rising) shape.rotation = new Vector3(90,0,0);
        var color = p.colorOverLifetime; color.enabled = true;
        color.color = Colors(new Color(5,3,.8f),new Color(3,.8f,.12f),new Color(.35f,.025f,.004f),1);
        var size = p.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.15f));
        var noise = p.noise; noise.enabled = true; noise.strength = .07f; noise.frequency = 1.5f; noise.scrollSpeed = .6f;
        var renderer = p.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = .8f;
        renderer.velocityScale = .025f;
        renderer.cameraVelocityScale = 0;
    }

    static void BuildMaterials()
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(Root+"Smoke Particle.mat");
        var emissive = AssetDatabase.LoadAssetAtPath<Shader>(Root+"EmberParticles.shadergraph");
        if (source == null || emissive == null) throw new Exception("Faltan shaders de partículas.");
        smoke = Material("CorridorSmoke",source,AssetDatabase.LoadAssetAtPath<Shader>(Root+"CorridorSmokeParticles.shadergraph"),Mask("SmokeWisps",0));
        flame = Material("CorridorFlames",source,emissive,Mask("FlameTongue",1));
        ember = Material("CorridorEmbers",source,emissive,Mask("EmberSoft",2));
    }

    static Material Material(string name, Material source, Shader shader, Texture2D texture)
    {
        var path = Root+name+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(source); AssetDatabase.CreateAsset(material,path); }
        material.shader = shader;
        material.SetTexture("_Sprite",texture);
        material.SetFloat("_SurfaceType",1);
        material.SetFloat("_RenderQueueType",4);
        material.SetFloat("_Use_Contact_Softness",0);
        material.SetFloat("_Use_Grayscale_as_Alpha",0);
        material.SetFloat("_Intensity",name == "CorridorSmoke" ? 1 : name == "CorridorFlames" ? 180 : 80);
        material.SetFloat("_EnableBlendModePreserveSpecularLighting",0);
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Procedural masks, not flat solid-color sprites. Transparent edges avoid
    // rectangular billboards; low-frequency noise breaks up each silhouette.
    static Texture2D Mask(string name, int kind)
    {
        const int n = 256;
        var texture = new Texture2D(n,n,TextureFormat.RGBA32,false);
        for (int y=0;y<n;y++) for (int x=0;x<n;x++)
        {
            float u=(x+.5f)/n, v=(y+.5f)/n, dx=(u-.5f)*2, dy=(v-.5f)*2;
            float noise=Mathf.PerlinNoise(u*6.7f+13,v*7.3f+19)*.65f+Mathf.PerlinNoise(u*15.1f,v*14.3f)*.35f;
            float alpha;
            if (kind==0)
                alpha=Mathf.Pow(Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy)),1.3f)*Mathf.SmoothStep(.12f,.8f,noise);
            else if (kind==1)
            {
                float center=.5f+Mathf.Sin(v*8.5f)*.07f*v;
                float width=.32f*Mathf.Pow(1-v,.75f)+.012f;
                float edge=Mathf.Clamp01(1-Mathf.Abs(u-center)/width);
                alpha=Mathf.Pow(edge,1.6f)*Mathf.SmoothStep(0,.12f,v)*Mathf.SmoothStep(0,.18f,1-v)*Mathf.Lerp(.3f,1,noise);
            }
            else alpha=Mathf.Pow(Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy)),2.5f);
            texture.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        texture.Apply();
        var path=Root+name+".png";
        File.WriteAllBytes(path,texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency=true;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
