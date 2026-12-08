using UnityEngine;
using UnityEngine.InputSystem;

// Dev-only combat overlay (Editor + Development Builds). F3 toggles it.
// Assign references in the Inspector; anything missing shows "MISSING".
public class CombatDebugOverlay : MonoBehaviour
{
    static CombatDebugOverlay inst;
    static string result, actor, stateAtHit;
    static float resultTime, sinceBlock = -1f;
    static bool heldAtHit;
    static EnemyCombat lastEnemy;

    // Called from EnemyWeaponHitbox when a hit is resolved.
    public static void Record(string r, GameObject attacker, float timeSinceBlock = -1f)
    {
        result = r; resultTime = Time.time; sinceBlock = timeSinceBlock;
        actor = attacker != null ? attacker.name : "-";
        lastEnemy = attacker != null ? attacker.GetComponentInParent<EnemyCombat>() : null;
        if (inst != null) { stateAtHit = inst.StateName(); heldAtHit = inst.combat != null && inst.combat.input.block; }
    }

    [SerializeField] PlayerCombat combat;
    [SerializeField] StateManager state;
    [SerializeField] PlayerPosture posture;
    [SerializeField] BlockZone blockZone;
    [Tooltip("Optional. If empty, the last enemy that attacked the player is shown.")]
    [SerializeField] EnemyCombat enemyOverride;
    [SerializeField] Key toggleKey = Key.F3;

    Animator anim; Collider playerHit, enemyHit;
    EnemyCombat shown; EnemyStateManager enemyState; EnemyPosture enemyPosture;
    bool show = true;

    void Awake()
    {
        if (!Debug.isDebugBuild) { Destroy(this); return; }   // false in release builds
        inst = this; result = null; lastEnemy = null;
        if (combat == null) 
        	return;

        // Cached once, never searched per frame.
        if (state == null) 
        	state = combat.GetComponent<StateManager>();
        	
        if (posture == null) 
        	posture = combat.GetComponent<PlayerPosture>();
        
        if (blockZone == null) 
        	blockZone = combat.GetComponentInChildren<BlockZone>(true);
        	
        anim = combat.GetComponentInChildren<Animator>();
        
        if (combat.weaponHitbox != null) 
        	playerHit = combat.weaponHitbox.GetComponent<Collider>();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame) 
        	show = !show;

        EnemyCombat e = enemyOverride != null ? enemyOverride : lastEnemy;
        if (e == shown) 
        	return;                                // re-cache only when the enemy changes
        shown = e;
        enemyState = e != null ? e.GetComponent<EnemyStateManager>() : null;
        enemyPosture = e != null ? e.GetComponentInChildren<EnemyPosture>(true) : null;
        WeaponHitbox h = e != null ? e.GetComponentInChildren<WeaponHitbox>(true) : null;
        enemyHit = h != null ? h.GetComponent<Collider>() : null;
    }

    string StateName() => state != null && state.currentState != null ? state.currentState.GetType().Name : "MISSING";
    static string On(Collider c) => c == null ? "MISSING" : c.enabled ? "ACTIVE" : "off";
    static string YN(bool b) => b ? "YES" : "no";
    static string Pair(float a, float b) => a.ToString("0.0") + "/" + b.ToString("0");

    void OnGUI()
    {
        if (!show) 
        	return;
        
        GUI.skin.label.fontSize = 14;
        
        if (combat == null) { GUI.Label(new Rect(10, 10, 400, 30), "COMBAT DEBUG: PlayerCombat MISSING"); return; }

        float x = anim != null ? anim.GetFloat("EvadeX") : 0f, y = anim != null ? anim.GetFloat("EvadeY") : 0f;
        string evade = anim == null ? "MISSING" : x * x + y * y < 0.0001f ? "none yet"
            : Mathf.Abs(y) >= Mathf.Abs(x) ? (y >= 0 ? "Forward" : "Back") : (x >= 0 ? "Right" : "Left");
        float left = combat.deflectWindow - (Time.time - combat.lastBlockTime);

        string t = $"COMBAT DEBUG [{toggleKey}]\n" +
            $"State: {StateName()}   Evade type: {evade}\n" +
            $"Posture: {(posture != null ? Pair(posture.posture, posture.maxPosture) : "MISSING")}   Guard broken: {YN(state != null && state.currentState == state.playerStunnedState)}\n" +
            $"isBlocking: {YN(combat.IsBlocking())}   BlockZone: {(blockZone == null ? "MISSING" : blockZone.IsActive ? "ENABLED" : "disabled")}\n" +
            $"Deflect window: {(combat.IsBlocking() ? (left > 0 ? left.ToString("0.00") + "s left" : "expired") : "closed")}   " +
            $"Counter window: {(combat.CanCounter ? combat.CounterTimeRemaining.ToString("0.00") + "s" : "closed")}\n" +
            $"Player hitbox: {On(playerHit)}\n" +
            "Not implemented in code: buffered block, avoidance window, attack phase, block-cancel\n" +
            "--- ENEMY " + (shown == null ? "(none yet)" : shown.name) + "\n";
        if (shown != null)
            t += $"State: {(enemyState != null && enemyState.CurrentState != null ? enemyState.CurrentState.GetType().Name : "MISSING")}   " +
                 $"Posture: {(enemyPosture != null ? Pair(enemyPosture.CurrentPosture, enemyPosture.MaxPosture) : "MISSING")}   Hitbox: {On(enemyHit)}\n";
        t += "--- LAST RESULT: " + (result == null ? "none yet" :
            $"{result} ({actor}, {Time.time - resultTime:0.0}s ago)\n   player state: {stateAtHit}, block held: {YN(heldAtHit)}, " +
            (sinceBlock >= 0 ? $"contact {sinceBlock:0.00}s after block start (window {combat.deflectWindow:0.00}s)" : "not blocking at contact"));

        GUI.Label(new Rect(10, 10, 600, 300), t);
    }
}
