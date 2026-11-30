using System;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class EnemyChase : MonoBehaviour
{
    // [เพิ่ม] แจ้งทุกครั้งที่ศัตรูตาย (QuestManager ใช้นับจำนวนที่ฆ่า)
    public static event Action<EnemyChase> OnAnyEnemyDied;

    public float moveSpeed = 2.5f;
    public float detectRange = 15f;
    public float attackRange = 1.5f;
    public int attackDamage = 10;
    public float attackCooldown = 1f;
    public int scoreValue = 10;

    [Header("Leash (ระยะไล่ล่า ไม่ตามทั้งแมพ)")]   // [เพิ่ม]
    [Tooltip("ถ้าไล่ไกลจากจุดเกิดเกินระยะนี้ หรือผู้เล่นหลุดระยะ Detect จะเดินกลับจุดเกิด")]
    public float leashRange = 25f;

    [Header("Ground (ยึดพื้น ไม่ให้ลอย)")]
    public LayerMask groundLayers = ~0;
    public float groundOffset = 0f;
    public float groundSnapSpeed = 20f;

    [Header("Death")]
    [Tooltip("Seconds to keep the body so the death animation can play (0 = remove instantly). Boss: try 3")]
    public float destroyDelay = 0f;

    [Header("Drop (ไอเทมที่ดรอปตอนตาย)")]
    [Tooltip("เว้นว่างได้ ถ้าเว้นว่างจะใช้ของจาก DropManager ในฉาก")]
    public GameObject dropPrefab;
    [Range(0f, 1f)] public float dropChance = 1f;

    Transform player;
    Health playerHealth;
    Health myHealth;
    float nextAttackTime;
    Vector3 home;         // [เพิ่ม] จุดเกิดของมอน
    bool returning;       // [เพิ่ม] กำลังเดินกลับจุดเกิด

    void Start()
    {
        myHealth = GetComponent<Health>();
        myHealth.OnDeath += Die;
        home = transform.position;

        if (GetComponent<EnemyHealthBar>() == null) gameObject.AddComponent<EnemyHealthBar>();

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<Health>();
        }
    }

    void Update()
    {
        if (myHealth.IsDead) return;

        SnapToGround();

        bool playerAlive = player != null && (playerHealth == null || !playerHealth.IsDead);

        Vector3 fromHome = transform.position - home;
        fromHome.y = 0f;
        float homeDist = fromHome.magnitude;

        float dist = float.MaxValue;
        Vector3 toPlayer = Vector3.zero;
        if (playerAlive)
        {
            toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            dist = toPlayer.magnitude;
        }

        bool hasTarget = playerAlive && dist <= detectRange && homeDist <= leashRange;

        // เสียเป้า (ผู้เล่นไกล/ตาย/ไล่ไกลเกิน) -> เดินกลับจุดเกิด
        if (!returning && !hasTarget && homeDist > 0.5f) returning = true;

        if (returning)
        {
            if (homeDist <= 0.5f) returning = false;
            else { MoveInDirection(home - transform.position); return; }
        }

        if (!hasTarget) return;

        if (dist > attackRange)
        {
            MoveInDirection(toPlayer);
        }
        else if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (playerHealth != null) playerHealth.TakeDamage(attackDamage);
        }
    }

    void MoveInDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        transform.position += dir * moveSpeed * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
    }

    void SnapToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 2f;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 10f, groundLayers, QueryTriggerInteraction.Ignore);

        float bestY = float.NegativeInfinity;
        bool found = false;
        foreach (var h in hits)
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
        if (GameManager.Instance != null) GameManager.Instance.AddScore(scoreValue);

        OnAnyEnemyDied?.Invoke(this);   // [เพิ่ม]

        if (UnityEngine.Random.value <= dropChance)
        {
            GameObject source = dropPrefab;
            if (source == null && DropManager.Instance != null) source = DropManager.Instance.dropObject;

            if (source != null)
            {
                GameObject item = Instantiate(source, transform.position, Quaternion.identity);
                item.SetActive(true);
            }
        }

        if (destroyDelay > 0f)
        {
            // keep the body for the death animation, but make it harmless
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }
        Destroy(gameObject, destroyDelay);
    }
}