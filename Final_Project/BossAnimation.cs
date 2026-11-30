using UnityEngine;

// Put this on the Boss INSTEAD of EnemyAnimation.
// It plays animation states by NAME (the same way PlayerController does), so the boss can use
// the same Animator Controller as the player (PlayerAnimator) or any controller that has these state names.
// The boss movement / damage comes from EnemyChase (it chases and hits the player by itself).
[RequireComponent(typeof(EnemyChase))]
[RequireComponent(typeof(Health))]
public class BossAnimation : MonoBehaviour
{
    [Header("Animator (empty = find in children)")]
    public Animator animator;

    [Header("State names (must match the state names in the Animator Controller)")]
    public string idleState = "idle";
    public string walkState = "walk";
    public string attackStateA = "attack-melee-right";
    public string attackStateB = "attack-melee-left";   // leave empty to always use A
    public string dieState = "die";

    [Header("Tuning")]
    public float walkSpeedThreshold = 0.3f;     // moving faster than this = walk animation
    public float attackAnimCooldown = 1f;       // keep equal to Attack Cooldown of EnemyChase
    public float attackAnimLength = 0.7f;       // how long the attack animation locks walk/idle
    public float crossFade = 0.1f;

    [Header("Sound (optional)")]
    public AudioClip attackSound;

    EnemyChase chase;
    Health health;
    Transform player;
    Vector3 lastPos;
    float nextAttackTime;
    float attackUntil;
    bool useA = true;
    bool dead;
    string current;

    void Awake()
    {
        chase = GetComponent<EnemyChase>();
        health = GetComponent<Health>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        lastPos = transform.position;
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        health.OnDeath += PlayDie;

        if (animator == null) { Debug.LogWarning("[BossAnimation] No Animator on the boss or its children"); return; }
        if (animator.runtimeAnimatorController == null) Debug.LogWarning("[BossAnimation] The boss Animator has no Controller assigned");
        Warn(idleState); Warn(walkState); Warn(attackStateA); Warn(dieState);
    }

    void OnDestroy()
    {
        if (health != null) health.OnDeath -= PlayDie;
    }

    void Warn(string state)
    {
        if (string.IsNullOrEmpty(state) || animator.runtimeAnimatorController == null) return;
        if (!animator.HasState(0, Animator.StringToHash(state)))
            Debug.LogWarning("[BossAnimation] State '" + state + "' not found in the Animator Controller");
    }

    void Update()
    {
        if (dead || animator == null) return;

        Vector3 d = transform.position - lastPos;
        d.y = 0f;
        float speed = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
        lastPos = transform.position;

        // attack animation when the player is in range
        if (player != null && Time.time >= nextAttackTime)
        {
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            if (to.magnitude <= chase.attackRange)
            {
                nextAttackTime = Time.time + attackAnimCooldown;
                attackUntil = Time.time + attackAnimLength;
                string st = (useA || string.IsNullOrEmpty(attackStateB)) ? attackStateA : attackStateB;
                useA = !useA;
                Play(st, true);
                PlayAttackSound();
                return;
            }
        }

        if (Time.time < attackUntil) return;   // let the attack animation finish

        Play(speed > walkSpeedThreshold ? walkState : idleState);
    }

    void PlayAttackSound()
    {
        if (attackSound == null) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(attackSound);
        else AudioSource.PlayClipAtPoint(attackSound, transform.position);
    }

    public void PlayDie()
    {
        if (dead) return;
        dead = true;
        Play(dieState, true);
    }

    void Play(string state, bool force = false)
    {
        if (animator == null || string.IsNullOrEmpty(state)) return;
        if (!force && current == state) return;
        current = state;
        animator.CrossFadeInFixedTime(state, crossFade);
    }
}