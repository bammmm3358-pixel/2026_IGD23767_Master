using UnityEngine;

public class EnemyAnimation : MonoBehaviour
{
    [Header("ตั้งค่า")]
    public float destroyDelay = 3f;      // รอกี่วินาทีหลังตายแล้วลบศพ
    public float attackAnimCooldown = 1f; // ควรเท่ากับ Attack Cooldown ของ EnemyChase

    private Animator anim;
    private Transform player;
    private EnemyChase chase;
    private Health health;
    private Vector3 lastPos;
    private float nextAttackTime;
    private bool isDead;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        chase = GetComponent<EnemyChase>();
        health = GetComponent<Health>();
        lastPos = transform.position;
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (isDead || anim == null) return;

        // 1) ท่าเดิน: วัดจากความเร็วจริงที่ขยับ
        float speed = (transform.position - lastPos).magnitude / Time.deltaTime;
        lastPos = transform.position;
        anim.SetFloat("Speed", speed, 0.1f, Time.deltaTime);

        // 2) ท่าตี: ถ้าอยู่ในระยะตี ให้เล่นท่าตีตามคูลดาวน์
        if (player != null && chase != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= chase.attackRange && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackAnimCooldown;
                anim.SetTrigger("Attack");
            }
        }

        // 3) ท่าตาย: เช็คเลือดหมด
        if (health != null && health.current <= 0f && Time.timeSinceLevelLoad > 0.5f)
        {
            PlayDie();
        }
    }

    // เรียกจาก On Death () ของ Health ก็ได้ (ไม่บังคับ)
    public void PlayDie()
    {
        if (isDead) return;
        isDead = true;

        anim.SetTrigger("Die");

        if (chase != null) chase.enabled = false;               // หยุดเดิน/หยุดตี
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;                   // กันตีซ้ำศพ

        Destroy(gameObject, destroyDelay);
    }
}