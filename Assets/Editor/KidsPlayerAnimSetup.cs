using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Sets up the player's animations: Idle, Walk, Run, Jump in one Animator Controller.
// Run it from: Tools > Kids Club > Setup Player Animations (safe to run again).
[InitializeOnLoad]
public static class KidsPlayerAnimSetup
{
    const string PlayerFolder = "Assets/Sprits/Player";
    const string ControllerPath = PlayerFolder + "/Player.controller";
    const string PendingFlag = "SetupPlayerAnim.pending"; // project root, outside Assets

    // Must match PlayerController: walk 3.5, run 6.5.
    const float MovingThreshold = 0.1f;
    const float RunThreshold = 5f;

    static KidsPlayerAnimSetup()
    {
        if (!File.Exists(PendingFlag)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(PendingFlag)) return;
            File.Delete(PendingFlag);
            Setup();
        };
    }

    [MenuItem("Tools/Kids Club/Setup Player Animations")]
    public static void Setup()
    {
        FixFrames();

        var idle = Clip("Idel/Idel Animation.anim");
        var walk = Clip("Walk/wake Animation.anim");
        var run = Clip("Run/Run Animation.anim");
        var jump = Clip("Jump/Jump Animation.anim");
        if (idle == null || walk == null || run == null || jump == null) return;

        SetLoop(idle, true);
        SetLoop(walk, true);
        SetLoop(run, true);
        SetLoop(jump, false); // crouch -> rise -> air pose, then hold the last frame until landing

        var controller = BuildController(idle, walk, run, jump);

        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            var animator = player.GetComponent<Animator>();
            Undo.RecordObject(animator, "Setup Player Animations");
            animator.runtimeAnimatorController = controller;
            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[KidsPlayerAnimSetup] Player animations ready: Idle, Walk, Run, Jump.");
    }

    // The frames were cropped to different sizes with a centre pivot, so the character
    // jumped up and down between frames. Use the full 256x256 canvas for every frame instead:
    // the art was drawn on the same canvas, so the feet stay in place.
    static void FixFrames()
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();

        foreach (var sub in new[] { "Idel", "Walk", "Run", "Jump" })
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PlayerFolder + "/" + sub }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.GetSourceTextureWidthAndHeight(out int w, out int h);

                var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
                dp.InitSpriteEditorDataProvider();
                var rects = dp.GetSpriteRects();
                var full = new Rect(0, 0, w, h);

                bool changed = false;
                foreach (var r in rects)
                {
                    if (r.rect == full && r.alignment == SpriteAlignment.Center) continue;
                    r.rect = full;                       // keeps the sprite ID, so the clips stay linked
                    r.alignment = SpriteAlignment.Center;
                    r.pivot = new Vector2(0.5f, 0.5f);
                    changed = true;
                }

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect) changed = true;
                if (!changed) continue;

                dp.SetSpriteRects(rects);
                var outlines = dp.GetDataProvider<ISpriteOutlineDataProvider>();
                if (outlines != null)
                    foreach (var r in rects) outlines.SetOutlines(r.spriteID, new List<Vector2[]>()); // old outlines were for the cropped rect
                dp.Apply();

                settings.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
        }
    }

    static AnimationClip Clip(string rel)
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(PlayerFolder + "/" + rel);
        if (c == null) Debug.LogError("[KidsPlayerAnimSetup] Missing clip: " + rel);
        return c;
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        if (s.loopTime == loop) return;
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        EditorUtility.SetDirty(clip);
    }

    static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip jump)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ac.AddParameter("VelocityY", AnimatorControllerParameterType.Float);

        var sm = ac.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle", new Vector3(300, 0));
        var sWalk = sm.AddState("Walk", new Vector3(550, -80));
        var sRun = sm.AddState("Run", new Vector3(550, 80));
        var sJump = sm.AddState("Jump", new Vector3(300, 200));
        sIdle.motion = idle; sIdle.speed = 0.7f;  // calm breathing
        sWalk.motion = walk;
        sRun.motion = run;  sRun.speed = 1.2f;
        sJump.motion = jump;
        sm.defaultState = sIdle;

        // Ground movement
        Go(sIdle, sWalk, ("Speed", AnimatorConditionMode.Greater, MovingThreshold), ("Speed", AnimatorConditionMode.Less, RunThreshold));
        Go(sIdle, sRun, ("Speed", AnimatorConditionMode.Greater, RunThreshold));
        Go(sWalk, sIdle, ("Speed", AnimatorConditionMode.Less, MovingThreshold));
        Go(sWalk, sRun, ("Speed", AnimatorConditionMode.Greater, RunThreshold));
        Go(sRun, sWalk, ("Speed", AnimatorConditionMode.Less, RunThreshold), ("Speed", AnimatorConditionMode.Greater, MovingThreshold));
        Go(sRun, sIdle, ("Speed", AnimatorConditionMode.Less, MovingThreshold));

        // In the air (jumping or falling off a ledge) -> Jump; landing -> Idle (then Walk/Run next frame)
        var toJump = sm.AddAnyStateTransition(sJump);
        Setup(toJump);
        toJump.canTransitionToSelf = false;
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        var land = sJump.AddTransition(sIdle);
        Setup(land);
        land.AddCondition(AnimatorConditionMode.If, 0, "Grounded");

        EditorUtility.SetDirty(ac);
        return ac;
    }

    static void Go(AnimatorState from, AnimatorState to, params (string p, AnimatorConditionMode m, float v)[] conds)
    {
        var t = from.AddTransition(to);
        Setup(t);
        foreach (var c in conds) t.AddCondition(c.m, c.v, c.p);
        // these only apply on the ground
        t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
    }

    static void Setup(AnimatorStateTransition t)
    {
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0f; // sprite animation: switch instantly
    }
}
