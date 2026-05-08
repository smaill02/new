// EveDriver.cs
// Translates EveCommand -> VRM blendshapes, head look, and gestures.
//
// Works with UniVRM 0.x (VRM 0) — uses VRMBlendShapeProxy.
// If you imported a VRM 1.0 model instead, see comments at bottom.
//
// Attach to the imported VRM root GameObject (the one with VRMBlendShapeProxy).

using System.Collections;
using UnityEngine;
using VRM;

public class EveDriver : MonoBehaviour
{
    [Header("References (auto-found if left empty)")]
    public VRMBlendShapeProxy blendShapeProxy;
    public Animator animator;
    public Transform head;                  // head bone, for gaze

    [Header("Tuning")]
    [Range(0f, 1f)] public float blinkIntervalMin = 2.5f;
    [Range(0f, 1f)] public float blinkIntervalMax = 6f;
    public float defaultHold = 2.5f;

    private Coroutine activeExpression;

    void Awake()
    {
        if (blendShapeProxy == null) blendShapeProxy = GetComponentInChildren<VRMBlendShapeProxy>();
        if (animator == null)        animator        = GetComponentInChildren<Animator>();
        if (animator != null && head == null)
            head = animator.GetBoneTransform(HumanBodyBones.Head);
    }

    void Start()
    {
        StartCoroutine(BlinkLoop());
    }

    public void Apply(EveCommand cmd)
    {
        if (cmd == null || string.IsNullOrEmpty(cmd.type)) return;

        switch (cmd.type)
        {
            case "emotion":   SetEmotion(cmd.emotion, Mathf.Clamp01(cmd.intensity), cmd.hold); break;
            case "say":       SetEmotion(cmd.emotion, Mathf.Clamp01(cmd.intensity), cmd.hold);
                              Debug.Log("[EVE] " + cmd.text); break;          // TTS hook later
            case "gesture":   PlayGesture(cmd.gesture); break;
            case "look":      LookAt(cmd.lookX, cmd.lookY); break;
            case "ping":      /* keepalive */ break;
        }
    }

    // ---- expressions ---------------------------------------------------------

    void SetEmotion(string emo, float intensity, float hold)
    {
        if (blendShapeProxy == null) return;
        if (activeExpression != null) StopCoroutine(activeExpression);
        activeExpression = StartCoroutine(EmotionRoutine(emo, intensity, hold > 0 ? hold : defaultHold));
    }

    IEnumerator EmotionRoutine(string emo, float intensity, float hold)
    {
        BlendShapePreset preset = MapEmotion(emo);

        // clear all
        foreach (BlendShapePreset p in new[] {
            BlendShapePreset.Joy, BlendShapePreset.Angry,
            BlendShapePreset.Sorrow, BlendShapePreset.Fun, BlendShapePreset.Neutral })
        {
            blendShapeProxy.ImmediatelySetValue(BlendShapeKey.CreateFromPreset(p), 0f);
        }

        // ramp up
        float t = 0f, ramp = 0.25f;
        while (t < ramp) { t += Time.deltaTime;
            blendShapeProxy.ImmediatelySetValue(BlendShapeKey.CreateFromPreset(preset), Mathf.Lerp(0, intensity, t/ramp));
            yield return null;
        }
        blendShapeProxy.ImmediatelySetValue(BlendShapeKey.CreateFromPreset(preset), intensity);

        yield return new WaitForSeconds(hold);

        // ramp down
        t = 0f;
        while (t < ramp) { t += Time.deltaTime;
            blendShapeProxy.ImmediatelySetValue(BlendShapeKey.CreateFromPreset(preset), Mathf.Lerp(intensity, 0, t/ramp));
            yield return null;
        }
        blendShapeProxy.ImmediatelySetValue(BlendShapeKey.CreateFromPreset(preset), 0f);
    }

    BlendShapePreset MapEmotion(string emo)
    {
        switch ((emo ?? "").ToLower())
        {
            case "joy":
            case "happy":     return BlendShapePreset.Joy;
            case "angry":
            case "mad":       return BlendShapePreset.Angry;
            case "sorrow":
            case "sad":       return BlendShapePreset.Sorrow;
            case "fun":
            case "playful":
            case "surprised": return BlendShapePreset.Fun;
            default:          return BlendShapePreset.Neutral;
        }
    }

    // ---- blink ---------------------------------------------------------------

    IEnumerator BlinkLoop()
    {
        var blink = BlendShapeKey.CreateFromPreset(BlendShapePreset.Blink);
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(blinkIntervalMin, blinkIntervalMax));
            float t = 0f;
            while (t < 0.08f) { t += Time.deltaTime;
                blendShapeProxy.ImmediatelySetValue(blink, t/0.08f); yield return null; }
            t = 0f;
            while (t < 0.12f) { t += Time.deltaTime;
                blendShapeProxy.ImmediatelySetValue(blink, 1f - t/0.12f); yield return null; }
            blendShapeProxy.ImmediatelySetValue(blink, 0f);
        }
    }

    // ---- gaze ----------------------------------------------------------------

    public void LookAt(float x, float y)
    {
        if (head == null) return;
        // simple bone offset; for production swap with VRMLookAtHead
        head.localRotation = Quaternion.Euler(-y * 20f, x * 30f, 0f);
    }

    // ---- gestures ------------------------------------------------------------

    public void PlayGesture(string g)
    {
        if (animator == null || string.IsNullOrEmpty(g)) return;
        // Add Animator triggers named: Wave, Nod, Shake, Idle
        animator.SetTrigger(char.ToUpper(g[0]) + g.Substring(1).ToLower());
    }

    // ----------------------------------------------------------------
    // Note for VRM 1.0 (UniVRM 0.116+ with `Vrm10Instance`):
    //   replace blendShapeProxy with `Vrm10Instance.Runtime.Expression.SetWeight(...)`
    //   using ExpressionKey.Happy/Angry/Sad/Relaxed/Surprised.
}
