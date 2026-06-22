using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        AlignY,          // Menyelaraskan koordinat Y dengan player
        FidgetX,         // Bergerak maju mundur acak di sumbu X dekat player
        ChaseAlign,      // Merangsek mendekati player untuk menyerang
        PreAttack,
        Attacking,
        SpecialRetreat,  // Menjauh dari player sebelum menyeruduk
        PreSpecial,
        SpecialDash,
        Stunned,
        Cooldown,
        Down,             // Musuh terjatuh (Down state)
        EnemyGetHit,      // State terkena pukulan (Get Hit)
        PostHitRetreat    // Mundur sedikit dari player setelah terkena hit (Stun Resist aktif)
    }

    [Header("AI State")]
    [Tooltip("Status AI musuh saat ini.")]
    public EnemyState currentState = EnemyState.Patrol;

    [Header("Combat Detection")]
    [Tooltip("Apakah musuh berada di bidang kedalaman (Y) yang sama sehingga bisa diserang player?")]
    public bool canBeHit;
    
    [Tooltip("Jarak deteksi untuk mendeteksi keberadaan Player.")]
    public float detectionRange = 7f;

    [Tooltip("Jarak toleransi Y agar musuh dianggap sejajar secara vertikal dengan Player.")]
    public float attackRangeY = 0.3f;

    [Tooltip("Jarak jangkauan X untuk melakukan serangan normal.")]
    public float attackRangeX = 1.5f;

    [Tooltip("Jangkauan Y maksimum untuk player memukul musuh (2.5D depth checking).")]
    public float attackableRange = 0.5f;

    [Header("Movement Settings")]
    [Tooltip("Kecepatan jalan patroli.")]
    public float patrolSpeed = 1.5f;
    [Tooltip("Kecepatan berlari mengejar/menjauh Player.")]
    public float chaseSpeed = 3f;
    [Tooltip("Radius area patroli acak dari titik awal.")]
    public float patrolRadius = 3f;

    [Header("Fidget (Maju Mundur X) Settings")]
    [Tooltip("Delay minimal fase maju-mundur acak.")]
    public float minTauntDelay = 1f;
    [Tooltip("Delay maksimal fase maju-mundur acak.")]
    public float maxTauntDelay = 3f;
    [Tooltip("Jarak minimal sumbu X yang dipertahankan dari player saat maju-mundur.")]
    public float minDistanceX = 1.8f;
    [Tooltip("Jarak maksimal sumbu X dari player saat maju-mundur.")]
    public float maxDistanceX = 3.5f;

    [Header("Normal Attack Settings")]
    [Tooltip("Jeda waktu diam sebelum menyerang setelah sejajar dengan Player.")]
    public float normalAttackDelay = 0.5f;
    [Tooltip("Waktu tunggu setelah menyerang sebelum mulai mengejar kembali.")]
    public float postAttackCooldown = 1.5f;

    [Header("Special Move Settings")]
    [Tooltip("Jarak minimal menjauh dari player sebelum melakukan srudukan.")]
    public float specialMinRetreatDistance = 4.5f;
    [Tooltip("Waktu diam sebentar sebelum menerjang (telegraphing).")]
    public float specialWindUpTime = 1f;
    [Tooltip("Kecepatan terjangan/srudukan.")]
    public float specialDashSpeed = 8f;
    [Tooltip("Durasi terjangan dalam detik.")]
    public float specialDashDuration = 0.6f;

    [Header("Stun Settings")]
    [Tooltip("Durasi stun ketika terkena bola basket bermeter tinggi.")]
    public float stunDuration = 2f;

    [Header("Down State Settings")]
    [Tooltip("Durasi musuh terkapar di tanah (down state) sebelum bangun kembali.")]
    public float downDuration = 3f;

    [Header("Get Hit Settings")]
    [Tooltip("Durasi stun/fase terkena pukul (Get Hit).")]
    public float getHitDuration = 1.0f;
    [Tooltip("Kekuatan dorongan terpental (knockback) saat terpukul.")]
    public float knockbackForce = 4f;

    [Header("Stun Resist Settings")]
    [Tooltip("Apakah musuh kebal terhadap hit/stun saat ini?")]
    public bool isStunResistActive = false;
    [Tooltip("Durasi kekebalan stun resist (dalam detik) setelah bangun dari Get Hit.")]
    public float stunResistDuration = 2f;
    private float stunResistTimer;

    [Header("Post Hit Retreat Settings")]
    [Tooltip("Durasi mundur sedikit dari player setelah pulih dari Get Hit (jika terpilih).")]
    public float postHitRetreatDuration = 0.6f;

    [Header("Animation References")]
    [Tooltip("Animator untuk mengontrol transisi animasi musuh.")]
    public Animator animator;

    private Transform player;
    private Rigidbody2D rb;
    private Vector2 startPosition;
    private Vector2 patrolTarget;
    private bool isPatrolTargetSet;
    private float patrolTimer;
    private float stateTimer;

    // Logika Maju Mundur X (Fidget)
    private float targetFidgetX;
    private bool isFidgetTargetSet;
    private float fidgetSubTimer;
    private bool isFidgetIdle;

    // Logika Special Move
    private bool hasDetectedPlayer = false;
    private int normalAttacksBeforeSpecial;
    private int normalAttackCounter = 0;

    // Logika Terjangan (Dash)
    private Vector2 dashDirection;
    private Vector2 targetDashPosition;
    private bool isDashing = false;
    [HideInInspector] public bool hasSrudukHit = false;

    void Start()
    {
        startPosition = transform.position;
        rb = GetComponent<Rigidbody2D>();
        
        // Pastikan Rigidbody2D dikonfigurasi dengan benar untuk 2.5D movement
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        RollNextSpecialAttackCounter();
    }

    void Update()
    {
        if (player == null) return;

        // Jalankan timer Stun Resist
        if (isStunResistActive)
        {
            stunResistTimer -= Time.deltaTime;
            if (stunResistTimer <= 0f)
            {
                isStunResistActive = false;
                Debug.Log(name + ": Stun Resist NON-AKTIF. Musuh bisa di-hit kembali.");
            }
        }

        // Cek kedalaman Y (2.5D depth) agar player bisa memukul musuh ini
        float yGap = Mathf.Abs(player.position.y - transform.position.y);
        canBeHit = yGap < attackableRange;

        // Cek pertama kali mendeteksi Player
        if (!hasDetectedPlayer)
        {
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            if (distToPlayer <= detectionRange)
            {
                hasDetectedPlayer = true;
                Debug.Log(name + ": Pertama kali mendeteksi Player! Meluncurkan Special Move!");
                RollNextSpecialAttackCounter();
                TriggerSpecialMove();
                return;
            }
        }

        // Tentukan arah hadap musuh ke player
        if (currentState == EnemyState.AlignY || 
            currentState == EnemyState.FidgetX || 
            currentState == EnemyState.ChaseAlign || 
            currentState == EnemyState.PreAttack || 
            currentState == EnemyState.PreSpecial ||
            currentState == EnemyState.SpecialRetreat ||
            currentState == EnemyState.PostHitRetreat)
        {
            LookAtPlayer();
        }

        // State Machine
        switch (currentState)
        {
            case EnemyState.Idle:
                rb.linearVelocity = Vector2.zero;
                PlayAnimation("EnemyIdle");
                break;
            case EnemyState.Patrol:
                UpdatePatrol();
                break;
            case EnemyState.AlignY:
                UpdateAlignY();
                break;
            case EnemyState.FidgetX:
                UpdateFidgetX();
                break;
            case EnemyState.ChaseAlign:
                UpdateChaseAlign();
                break;
            case EnemyState.PreAttack:
                UpdatePreAttack();
                break;
            case EnemyState.Attacking:
                UpdateAttacking();
                break;
            case EnemyState.SpecialRetreat:
                UpdateSpecialRetreat();
                break;
            case EnemyState.PreSpecial:
                UpdatePreSpecial();
                break;
            case EnemyState.SpecialDash:
                UpdateSpecialDash();
                break;
            case EnemyState.Stunned:
                UpdateStunned();
                break;
            case EnemyState.Down:
                UpdateDown();
                break;
            case EnemyState.EnemyGetHit:
                UpdateGetHit();
                break;
            case EnemyState.PostHitRetreat:
                UpdatePostHitRetreat();
                break;
            case EnemyState.Cooldown:
                UpdateCooldown();
                break;
        }
    }

    void FixedUpdate()
    {
        if (player == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 retreatDir = Vector2.zero;

        // Jalankan pergerakan berdasarkan State di FixedUpdate agar sinkron dengan fisika Unity
        switch (currentState)
        {
            case EnemyState.Patrol:
                MoveTowards(patrolTarget, patrolSpeed);
                break;

            case EnemyState.AlignY:
                // Bergerak menyelaraskan posisi Y terlebih dahulu
                Vector2 alignTarget = new Vector2(transform.position.x, player.position.y);
                MoveTowards(alignTarget, chaseSpeed);
                break;

            case EnemyState.FidgetX:
                if (isFidgetIdle)
                {
                    rb.linearVelocity = Vector2.zero;
                }
                else
                {
                    // Maju mundur acak di sumbu X sambil tetap menyelaraskan posisi Y dengan player
                    Vector2 fidgetTarget = new Vector2(targetFidgetX, player.position.y);
                    MoveTowards(fidgetTarget, patrolSpeed);
                }
                break;

            case EnemyState.ChaseAlign:
                // Setelah taunt selesai, merangsek mendekati Player dengan kecepatan 30% lebih cepat
                MoveTowards(player.position, chaseSpeed * 1.3f);
                break;

            case EnemyState.SpecialRetreat:
                {
                    // Menjauh dari Player
                    retreatDir = ((Vector2)transform.position - (Vector2)player.position).normalized;
                    if (retreatDir == Vector2.zero) retreatDir = Vector2.left; // Fallback
                    rb.linearVelocity = retreatDir * chaseSpeed;
                    break;
                }

            case EnemyState.SpecialDash:
                // Menerjang kencang
                rb.linearVelocity = dashDirection * specialDashSpeed;
                break;

            case EnemyState.EnemyGetHit:
                // Jangan paksa velocity ke nol, biarkan knockback meluncur alami
                break;

            case EnemyState.PostHitRetreat:
                {
                    // Menjauh dari Player sedikit
                    retreatDir = ((Vector2)transform.position - (Vector2)player.position).normalized;
                    if (retreatDir == Vector2.zero) retreatDir = Vector2.left; // Fallback
                    rb.linearVelocity = retreatDir * chaseSpeed;
                    break;
                }

            default:
                rb.linearVelocity = Vector2.zero;
                break;
        }
    }

    void MoveTowards(Vector2 target, float speed)
    {
        Vector2 currentPos = transform.position;
        Vector2 dir = (target - currentPos).normalized;
        rb.linearVelocity = dir * speed;
    }

    void LookAtPlayer()
    {
        if (player == null) return;
        if (player.position.x > transform.position.x)
        {
            transform.localScale = new Vector3(-Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }
        else if (player.position.x < transform.position.x)
        {
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }
    }

    void UpdatePatrol()
    {
        // Jika mendeteksi player, langsung selaraskan koordinat Y
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        if (distToPlayer <= detectionRange)
        {
            currentState = EnemyState.AlignY;
            isFidgetTargetSet = false;
            return;
        }

        patrolTimer += Time.deltaTime;
        
        // Cari target patroli baru jika sudah sampai atau waktu habis
        if (!isPatrolTargetSet || patrolTimer >= 3f || Vector2.Distance(transform.position, patrolTarget) < 0.2f)
        {
            SetRandomPatrolTarget();
        }

        // Tentukan animasi patroli
        if (rb.linearVelocity.magnitude > 0.1f)
        {
            PlayAnimation("EnemyRun");
        }
        else
        {
            PlayAnimation("EnemyIdle");
        }
    }

    void SetRandomPatrolTarget()
    {
        Vector2 randomOffset = Random.insideUnitCircle * patrolRadius;
        patrolTarget = startPosition + randomOffset;
        isPatrolTargetSet = true;
        patrolTimer = 0f;
    }

    void UpdateAlignY()
    {
        float yGap = Mathf.Abs(player.position.y - transform.position.y);
        
        PlayAnimation("EnemyRun");

        // Jika Y sudah sejajar, pindah ke fase FidgetX (maju-mundur)
        if (yGap <= attackRangeY)
        {
            currentState = EnemyState.FidgetX;
            stateTimer = Random.Range(minTauntDelay, maxTauntDelay); // Tentukan delay acak di inspector
            fidgetSubTimer = 0f;
            isFidgetTargetSet = false;
            Debug.Log(name + ": Y sejajar. Memulai fase fidget selama " + stateTimer + " detik.");
        }
    }

    void UpdateFidgetX()
    {
        stateTimer -= Time.deltaTime; // Waktu total fase fidget sebelum masuk ChaseAlign
        if (stateTimer <= 0f)
        {
            // Selesai delay acak, mulai kejar player secara langsung
            currentState = EnemyState.ChaseAlign;
            Debug.Log(name + ": Selesai fase fidget. Sekarang mengejar player (Chase Align)!");
            return;
        }

        fidgetSubTimer -= Time.deltaTime;
        if (fidgetSubTimer <= 0f)
        {
            // Ganti sub-state: 50% peluang untuk diam (idle), 50% untuk bergerak maju-mundur
            isFidgetIdle = Random.value > 0.5f;
            
            if (isFidgetIdle)
            {
                // Diam selama 0.5 s.d 1.5 detik
                fidgetSubTimer = Random.Range(0.5f, 1.5f);
                rb.linearVelocity = Vector2.zero;
                PlayAnimation("EnemyIdle");
            }
            else
            {
                // Pilih target bergerak baru
                bool isRight = transform.position.x > player.position.x;
                float targetOffset = Random.Range(minDistanceX, maxDistanceX);
                targetFidgetX = player.position.x + (isRight ? targetOffset : -targetOffset);
                
                // Bergerak selama 1.0 s.d 2.0 detik
                fidgetSubTimer = Random.Range(1.0f, 2.0f);
                PlayAnimation("EnemyRun");
            }
        }
    }

    void UpdateChaseAlign()
    {
        // Jika player terlalu jauh, kembali patroli
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        if (distToPlayer > detectionRange * 1.5f)
        {
            currentState = EnemyState.Patrol;
            isPatrolTargetSet = false;
            return;
        }

        PlayAnimation("EnemyRun");

        float yGap = Mathf.Abs(player.position.y - transform.position.y);
        float xGap = Mathf.Abs(player.position.x - transform.position.x);

        // Jika sudah sejajar secara vertikal (Y) dan dalam jangkauan serang horizontal (X)
        if (yGap <= attackRangeY && xGap <= attackRangeX)
        {
            rb.linearVelocity = Vector2.zero;

            // Tentukan jenis serangan berikutnya
            if (normalAttackCounter >= normalAttacksBeforeSpecial)
            {
                TriggerSpecialMove();
            }
            else
            {
                TriggerNormalAttack();
            }
        }
    }

    void TriggerNormalAttack()
    {
        currentState = EnemyState.PreAttack;
        stateTimer = normalAttackDelay;
        PlayAnimation("EnemyIdle");
        Debug.Log(name + ": Sejajar dengan player. Bersiap melakukan serangan biasa...");
    }

    void UpdatePreAttack()
    {
        PlayAnimation("EnemyIdle");
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            ExecuteNormalAttack();
        }
    }

    void ExecuteNormalAttack()
    {
        // Poin 2: Animasi EnemyHitNorm ketika normal attack
        Debug.Log(name + ": MELAKUKAN SERANGAN BIASA!");
        PlayAnimation("EnemyHitNorm");
        
        currentState = EnemyState.Attacking;
        stateTimer = 0.5f; // Estimasi durasi animasi serangan normal
        normalAttackCounter++;
    }

    void UpdateAttacking()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            currentState = EnemyState.Cooldown;
            stateTimer = postAttackCooldown;
        }
    }

    void TriggerSpecialMove()
    {
        currentState = EnemyState.SpecialRetreat;
        stateTimer = 2.0f; // Batas waktu maksimal mundur agar tidak stuck
        PlayAnimation("EnemyRun");
        Debug.Log(name + ": Bersiap Special Move! Menjauh dari player...");
    }

    void UpdateSpecialRetreat()
    {
        PlayAnimation("EnemyRun");
        
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        stateTimer -= Time.deltaTime;

        // Berhenti menjauh jika jarak minimal tercapai atau batas waktu habis
        if (distToPlayer >= specialMinRetreatDistance || stateTimer <= 0f)
        {
            currentState = EnemyState.PreSpecial;
            stateTimer = specialWindUpTime;
            rb.linearVelocity = Vector2.zero;
            PlayAnimation("EnemyIdle"); // Siap-siap sruduk = EnemyIdle
            Debug.Log(name + ": Jarak ideal tercapai. Diam bersiap menyeruduk...");
        }
    }

    void UpdatePreSpecial()
    {
        PlayAnimation("EnemyIdle"); // Siap-siap sruduk = EnemyIdle
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            ExecuteSpecialDash();
        }
    }

    void ExecuteSpecialDash()
    {
        targetDashPosition = player.position;
        Vector2 currentPos = transform.position;
        dashDirection = (targetDashPosition - currentPos).normalized;
        if (dashDirection == Vector2.zero)
        {
            dashDirection = Vector2.right;
        }

        // Balik arah badan ke arah terjangan (dibalik sesuai aset)
        if (dashDirection.x > 0f)
        {
            transform.localScale = new Vector3(-Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }
        else if (dashDirection.x < 0f)
        {
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }

        currentState = EnemyState.SpecialDash;
        stateTimer = specialDashDuration;
        isDashing = true;
        hasSrudukHit = false;

        PlayAnimation("EnemySruduk"); // Sedang sruduk = EnemySruduk
        Debug.Log(name + ": MENERJANG ke arah posisi terakhir Player: " + targetDashPosition);
    }

    void UpdateSpecialDash()
    {
        PlayAnimation("EnemySruduk");
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            StopSpecialDash();
        }
    }

    void StopSpecialDash()
    {
        isDashing = false;
        hasSrudukHit = false;

        RollNextSpecialAttackCounter();

        currentState = EnemyState.Cooldown;
        stateTimer = postAttackCooldown;
        
        PlayAnimation("EnemyIdle"); // Selesai sruduk kembali ke idle
    }

    void UpdateStunned()
    {
        PlayAnimation("EnemyIdle");
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            Debug.Log(name + ": Selesai Stun. Kembali menyelaraskan Y.");
            currentState = EnemyState.AlignY;
        }
    }

    void UpdateDown()
    {
        PlayAnimation("EnemyDown"); // Poin 2: Tetap play EnemyDown saat terkapar
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            Debug.Log(name + ": Bangun kembali dari down state. Kembali ke Patrol.");
            RollNextSpecialAttackCounter();
            currentState = EnemyState.Patrol;
            isPatrolTargetSet = false;
        }
    }

    public void TriggerDownState()
    {
        // Semua state dibatalkan
        currentState = EnemyState.Down;
        stateTimer = downDuration;
        isDashing = false; // Batalkan terjangan/srudukan jika ada
        rb.linearVelocity = Vector2.zero; // Hentikan pergerakan
        
        // Selalu hadapkan musuh ke player saat roboh
        LookAtPlayer();
        
        PlayAnimation("EnemyDown"); // Poin 2: Play animasi EnemyDown
    }

    void UpdateCooldown()
    {
        PlayAnimation("EnemyIdle");
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            // Setelah cooldown serangan, selaraskan kembali Y
            currentState = EnemyState.AlignY;
        }
    }

    void UpdateGetHit()
    {
        stateTimer -= Time.deltaTime;

        // Kurangi kecepatan knockback secara perlahan (efek gesekan)
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, 8f * Time.deltaTime);

        // Jika tidak ada kombo lanjutan, kembali ke Patrol (atau mundur sedikit dulu)
        if (stateTimer <= 0f)
        {
            // Aktifkan Stun Resist setelah selesai dari GetHit
            isStunResistActive = true;
            stunResistTimer = stunResistDuration;

            // Roll peluang 50/50 untuk langsung patroli atau mundur sedikit dari player
            bool shouldRetreat = Random.value > 0.5f;

            if (shouldRetreat)
            {
                currentState = EnemyState.PostHitRetreat;
                stateTimer = postHitRetreatDuration;
                Debug.Log(name + ": GetHit selesai. Stun Resist AKTIF. Memilih MUNDUR sedikit sebelum patrol.");
            }
            else
            {
                RollNextSpecialAttackCounter();
                currentState = EnemyState.Patrol;
                isPatrolTargetSet = false;
                Debug.Log(name + ": GetHit selesai. Stun Resist AKTIF. Memilih LANGSUNG patrol.");
            }
        }
    }

    void UpdatePostHitRetreat()
    {
        PlayAnimation("EnemyRun"); // Melangkah mundur
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            RollNextSpecialAttackCounter();
            currentState = EnemyState.Patrol;
            isPatrolTargetSet = false;
            Debug.Log(name + ": Selesai mundur pasca hit. Kembali ke Patrol.");
        }
    }

    public void TriggerGetHit()
    {
        // Ketika down, enemy tidak bisa di-hit
        if (currentState == EnemyState.Down) return;

        // Poin 1: Jika Stun Resist aktif, abaikan hitstun/knockback/animasi hit (tetap terima hit log)
        if (isStunResistActive)
        {
            Debug.Log(name + ": Kebal Hit (Stun Resist AKTIF)!");
            return;
        }
        
        // Poin 2: Semua state dibatalkan kecuali state sruduk (SpecialDash)
        if (currentState == EnemyState.SpecialDash) return;

        currentState = EnemyState.EnemyGetHit;
        stateTimer = getHitDuration;
        isDashing = false; // Batalkan status dash normal jika ada

        // Selalu hadapkan musuh ke arah player saat terkena hit (biar berbalik jika dipukul dari belakang)
        LookAtPlayer();

        // Poin 3: Play animasi EnemyHit
        PlayAnimation("EnemyHit");

        // Poin 4: Berikan knockback menjauh dari player
        if (player != null)
        {
            Vector2 knockbackDir = ((Vector2)transform.position - (Vector2)player.position).normalized;
            if (knockbackDir == Vector2.zero) knockbackDir = Vector2.right; // Fallback
            
            rb.linearVelocity = knockbackDir * knockbackForce;
        }

        Debug.Log(name + ": Masuk ke state EnemyGetHit!");
    }

    // Dipanggil dari BasketballController saat bola mengenainya
    public void TakeDamage(float shotValue = 0f)
    {
        // Ketika down, enemy tidak bisa di-hit
        if (currentState == EnemyState.Down) return;

        // Poin 1: Jika Stun Resist aktif, abaikan hitstun/knockback/animasi hit (tetap terima hit log)
        if (isStunResistActive)
        {
            Debug.Log(name + ": Kebal Hit (Stun Resist AKTIF) - Bola diabaikan!");
            return;
        }

        if (shotValue > 90f)
        {
            Debug.Log("stun");
            currentState = EnemyState.Stunned;
            stateTimer = stunDuration;
            isDashing = false; // Batalkan terjangan jika terkena stun
            rb.linearVelocity = Vector2.zero;
            PlayAnimation("EnemyIdle");
        }
        else
        {
            Debug.Log("hit");
        }
    }

    void RollNextSpecialAttackCounter()
    {
        normalAttacksBeforeSpecial = Random.Range(0, 4);
        normalAttackCounter = 0;
        Debug.Log(name + ": Merandom serangan selanjutnya. Butuh " + normalAttacksBeforeSpecial + " serangan biasa sebelum Special Move berikutnya.");
    }

    void PlayAnimation(string stateName)
    {
        if (animator != null)
        {
            animator.Play(stateName);
        }
    }

    private void CheckPlayerSruduk(GameObject other)
    {
        // Mekanisme hit/stun srudukan diproses secara presisi oleh PlayerBody pada GameObject anak (Kepala)
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerSruduk(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        CheckPlayerSruduk(other.gameObject);
    }
}