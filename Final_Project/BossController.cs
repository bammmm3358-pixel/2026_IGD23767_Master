using UnityEngine;

// Boss-only script. Put it on the Boss INSTEAD of EnemyChase + BossAnimation (remove those two).
//  - chases the player, plays the attack animation and hits the player
//  - plays animations by state name (idle / walk / attack / die) from the Boss Animator Controller
//  - ALWAYS dies after exactly "Hits To Kill" player hits, whatever weapon is used
// QuestManager only needs the boss to have Health, so nothing else has to change.
[RequireComponent(typeof(Health))]
public class BossController : MonoBehaviour
{
    [Header("Fight")]
    [Min(1)] public int hitsToKill = 10;        // the player must hit the boss this many times
    public float moveSpeed = 3.5f;
    public float turnSpeed = 8f;
    public float detectRange = 60f;             // chases the player inside this distance
    public float attackRange = 3f;
    public int attackDamage = 20;
    public float attackCooldown = 1.5f;
    [Tooltip("Seconds after the attack animation starts until the damage lands")]
    public float attackHitDelay = 0.35f;
    [Tooltip("How long the attack animation locks walking")]
    public float attackAnimLength = 0.8f;
    public int scoreValue = 100;

    [Header("Ground (keeps the boss on the floor)")]
    public bool snapToGround = true;
    public LayerMask groundLayers = ~0;
    public float groundOffset = 0f;
    public float groundSnapSpeed = 20f;

    [Header("Animator (empty = find in children)")]
    public Animator animator;
    [Header("State names (must match the Animator Controller)")]
    public string idleState = "idle";
    public string walkState = "walk";
    public string attackStateA = "attack-melee-left";
    public string attackStateB = "";            // optional second attack, e.g. attack-melee-right
    public string dieState = "die";
    public float walkSpeedThreshold = 0.3f;
    public float crossFade = 0.1f;

    [Header("Death")]
    public float destroyDelay = 3f;             // keep the body so the die animation can play

    [Header("Sound (optional)")]
    public AudioClip attackSound;

    Health health;
    Transform player;
    Health playerHealth;
    Vector3 lastPos;
    float nextAttackTime, attackUntil, hitAt;
    bool hitPending, useA = true, dead, resetting;
    int hits;
    float lastHealth;
    string current;

    void Awake()
    {
        health = GetComponent<Health>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        lastPos = transform.position;
    }

    System.Collections.IEnumerator Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<Health>();
        }

        health.OnDeath += Die;
        lastHealth = health.current;

        if (animator == null) Debug.LogWarning("[Boss] No Animator on the boss or its children");
        else if (animator.runtimeAnimatorController == null) Debug.LogWarning("[Boss] The boss Animator has no Controller");
        else { Warn(idleState); Warn(walkState); Warn(attackStateA); Warn(dieState); }

        // subscribe one frame later so the boss health bar is updated BEFORE us
        yield return null;
        health.OnHealthChanged += OnHealthChanged;
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDeath -= Die;
            health.OnHealthChanged -= OnHealthChanged;
        }
    }

    void Warn(string state)
    {
        if (string.IsNullOrEmpty(state)) return;
        if (!animator.HasState(0, Animator.StringToHash(state)))
            Debug.LogWarning("[Boss] State '" + state + "' not found in the Animator Controller");
    }

    // ================= Fixed number of hits =================
    // Every time the boss loses health we count one hit and set the health to exactly
    // (hitsToKill - hits) / hitsToKill of the max, no matter how strong the player's hit was.
    void OnHealthChanged(float cur, float max)
    {
        if (resetting || dead) return;

        if (cur < lastHealth - 0.001f)
        {
            hits++;
            float target = hits >= hitsToKill ? 0f : max * (hitsToKill - hits) / hitsToKill;

            resetting = true;
            health.current = target;
            if (target > 0f) health.Heal(0f);   // refresh the boss bar with the corrected value
            resetting = false;

            lastHealth = health.current;
        }
        else
        {
            lastHealth = cur;
        }
    }

    // ================= Behaviour =================
    void Update()
    {
        if (dead) return;
        if (snapToGround) SnapToGround();

        bool playerAlive = player != null && (playerHealth == null || !playerHealth.IsDead);
        Vector3 to = Vector3.zero;
        float dist = float.MaxValue;
        if (playerAlive)
        {
            to = player.position - transform.position;
            to.y = 0f;
            dist = to.magnitude;
        }

        // the damage of an attack lands a moment after the animation starts
        if (hitPending && Time.time >= hitAt)
        {
            hitPending = false;
            if (playerAlive && playerHealth != null && dist <= attackRange + 0.75f)
                playerHealth.TakeDamage(attackDamage);
        }

        bool attacking = Time.time < attackUntil;

        if (playerAlive && dist <= detectRange)
        {
            if (dist > attackRange)
            {
                if (!attacking)
                {
                    transform.position += to.normalized * moveSpeed * Time.deltaTime;
                    Face(to);
                }
            }
            else
            {
                Face(to);
                if (!attacking && Time.time >= nextAttackTime) StartAttack();
            }
        }

        // animation
        Vector3 d = transform.position - lastPos;
        d.y = 0f;
        float speed = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
        lastPos = transform.position;

        if (Time.time < attackUntil) return;   // let the attack animation play
        Play(speed > walkSpeedThreshold ? walkState : idleState);
    }

    void StartAttack()
    {
        nextAttackTime = Time.time + attackCooldown;
        attackUntil = Time.time + attackAnimLength;
        hitAt = Time.time + attackHitDelay;
        hitPending = true;

        string st = (useA || string.IsNullOrEmpty(attackStateB)) ? attackStateA : attackStateB;
        useA = !useA;
        Play(st, true);

        if (attackSound != null)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(attackSound);
            else AudioSource.PlayClipAtPoint(attackSound, transform.position);
        }
    }

    void Face(Vector3 to)
    {
        if (to.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), turnSpeed * Time.deltaTime);
    }

    void SnapToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 2f;
        RaycastHit[] rh = Physics.RaycastAll(origin, Vector3.down, 10f, groundLayers, QueryTriggerInteraction.Ignore);

        float bestY = float.NegativeInfinity;
        bool found = false;
        foreach (var h in rh)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player") || h.collider.CompareTag("Enemy")) continue;
            if (h.point.y > bestY) { bestY = h.point.y; found = true; }
        }
        if (!found) return;

        Vector3 p = transform.position;
        p.y = Mathf.MoveTowards(p.y, bestY + groundOffset, groundSnapSpeed * Time.deltaTime);
        transform.position = p;
    }

    void Die()
    {
        if (dead) return;
        dead = true;
        hitPending = false;

        if (GameManager.Instance != null) GameManager.Instance.AddScore(scoreValue);
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;   // no more hits on the body
        Play(dieState, true);
        Destroy(gameObject, destroyDelay);
    }

    void Play(string state, bool force = false)
    {
        if (animator == null || string.IsNullOrEmpty(state)) return;
        if (!force && current == state) return;
        current = state;
        animator.CrossFadeInFixedTime(state, crossFade);
    }
}