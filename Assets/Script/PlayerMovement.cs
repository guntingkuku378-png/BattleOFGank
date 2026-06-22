using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public enum PlayerState
    {
        Default,    // Idle & Run
        Blocking,   // Memblokir (tidak bisa bergerak)
        Dashing,    // Meluncur cepat (dash)
        Attacking,  // Melakukan kombo pukulan (tidak bisa bergerak)
        Hit         // Terkena hit (tidak bisa melakukan apa-apa, seperti terkena Stun)
    }

    [Header("State")]
    [Tooltip("Status pemain saat ini.")]
    public PlayerState currentState = PlayerState.Default;

    [Header("Movement")]
    [Tooltip("Kecepatan gerak normal pemain.")]
    public float moveSpeed = 5f;

    [Header("Dash Settings")]
    [Tooltip("Kecepatan meluncur saat dash.")]
    public float dashSpeed = 12f;
    
    [Tooltip("Durasi dash dalam detik.")]
    public float dashDuration = 0.25f;

    [Header("Animation References")]
    [Tooltip("Animator untuk mengontrol transisi animasi MC.")]
    public Animator animator;

    // Nama-nama State Animasi
    private const string ANIM_IDLE = "MCIdle";
    private const string ANIM_RUN = "MCRun";
    private const string ANIM_BLOCK = "MCBlock";
    private const string ANIM_DASH = "MCDash";
    private const string ANIM_ATTACK1 = "Attack1";
    private const string ANIM_ATTACK2 = "Attack2";
    private const string ANIM_ATTACK3 = "Attack3";
    private const string ANIM_ATTACK4 = "Attack4";

    private Rigidbody2D rb;
    private Vector2 moveInput;

    // Variabel Dash
    private float dashTimer;
    private Vector2 dashDirection;

    // Variabel Kombo Attack
    [HideInInspector] public int currentAttackIndex = 0; // Menyimpan Attack1, Attack2, Attack3, atau Attack4
    [HideInInspector] public bool isPerfectComboFinisher = false; // Menandai jika kombo ZZZX sukses
    private bool wantsNextZ = false;
    private bool canInputCombo = false;

    // Variabel Hit / Stun
    private float hitTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        
        // Memastikan konfigurasi 2.5D Rigidbody
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    void Update()
    {
        // Jika dalam state Hit/Stun, kurangi timer dan abaikan input kontrol
        if (currentState == PlayerState.Hit)
        {
            HandleHitUpdate();
            return;
        }

        // Poin 5 & 6: Tombol X (High Punch) menginterupsi state apapun
        if (Input.GetKeyDown(KeyCode.X))
        {
            ExecuteAttack(4);
            return;
        }

        // Jalankan logika input berdasarkan State
        switch (currentState)
        {
            case PlayerState.Default:
                HandleDefaultUpdate();
                break;
            case PlayerState.Blocking:
                HandleBlockingUpdate();
                break;
            case PlayerState.Dashing:
                HandleDashingUpdate();
                break;
            case PlayerState.Attacking:
                HandleAttackingUpdate();
                break;
        }
    }

    void FixedUpdate()
    {
        // Jalankan pergerakan fisika Rigidbody2D di FixedUpdate
        switch (currentState)
        {
            case PlayerState.Default:
                rb.linearVelocity = moveInput * moveSpeed;
                break;

            case PlayerState.Dashing:
                rb.linearVelocity = dashDirection * dashSpeed;
                break;

            case PlayerState.Blocking:
            case PlayerState.Attacking:
            case PlayerState.Hit:
                // Player tidak bisa bergerak saat memblokir, menyerang, atau terkena hit
                rb.linearVelocity = Vector2.zero;
                break;
        }
    }

    // --- LOGIKA UPDATE PER STATE ---

    void HandleDefaultUpdate()
    {
        // Poin 2: Pergerakan menggunakan Arrow keys (dan WASD secara default)
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");
        moveInput.Normalize();

        // Mengatur animasi Idle & Run
        if (moveInput != Vector2.zero)
        {
            PlayAnimation(ANIM_RUN);

            // Balik arah sprite (Flip scale X) berdasarkan arah horizontal input
            if (moveInput.x > 0f)
            {
                transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
            }
            else if (moveInput.x < 0f)
            {
                transform.localScale = new Vector3(-Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
            }
        }
        else
        {
            // Poin 1: Play animasi Idle ketika tidak ngapa-ngapain
            PlayAnimation(ANIM_IDLE);
        }

        // Poin 3: Blokir serangan dengan menekan tombol C
        if (Input.GetKey(KeyCode.C))
        {
            TransitionToState(PlayerState.Blocking);
            return;
        }

        // Poin 4: Dash dengan menekan Shift (Left Shift atau Right Shift)
        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
        {
            StartDash();
            return;
        }

        // Poin 5: Low Punch dengan menekan tombol Z
        if (Input.GetKeyDown(KeyCode.Z))
        {
            ExecuteAttack(1);
        }
    }

    void HandleBlockingUpdate()
    {
        PlayAnimation(ANIM_BLOCK);

        // Jika tombol C dilepas, kembalikan ke pergerakan normal
        if (!Input.GetKey(KeyCode.C))
        {
            TransitionToState(PlayerState.Default);
        }
    }

    void StartDash()
    {
        TransitionToState(PlayerState.Dashing);
        dashTimer = dashDuration;

        // Tentukan arah dash: gunakan input pergerakan jika ada, jika tidak, gunakan hadapan badan (scale X)
        dashDirection = moveInput;
        if (dashDirection == Vector2.zero)
        {
            float lookX = transform.localScale.x > 0 ? 1f : -1f;
            dashDirection = new Vector2(lookX, 0f).normalized;
        }

        PlayAnimation(ANIM_DASH);
    }

    void HandleDashingUpdate()
    {
        dashTimer -= Time.deltaTime;
        if (dashTimer <= 0f)
        {
            TransitionToState(PlayerState.Default);
        }
    }

    void ExecuteAttack(int attackIndex)
    {
        TransitionToState(PlayerState.Attacking);

        // Perfect combo finisher terjadi jika melancarkan Attack4 (X) langsung setelah Attack3 (Z ketiga)
        isPerfectComboFinisher = (attackIndex == 4 && currentAttackIndex == 3);

        currentAttackIndex = attackIndex;
        wantsNextZ = false;
        canInputCombo = false; // Reset combo window at start of new attack

        string animName = "";
        switch (attackIndex)
        {
            case 1: animName = ANIM_ATTACK1; break;
            case 2: animName = ANIM_ATTACK2; break;
            case 3: animName = ANIM_ATTACK3; break;
            case 4: animName = ANIM_ATTACK4; break;
        }

        PlayAnimation(animName);
    }

    void HandleAttackingUpdate()
    {
        // Poin 1: Rekam input Z jika jendela kombo sudah dibuka
        if (Input.GetKeyDown(KeyCode.Z))
        {
            if (canInputCombo && (currentAttackIndex == 1 || currentAttackIndex == 2))
            {
                wantsNextZ = true;
                Debug.Log(name + ": Input Z terekam untuk kombo berikutnya.");
            }
        }
    }

    void HandleHitUpdate()
    {
        hitTimer -= Time.deltaTime;
        if (hitTimer <= 0f)
        {
            Debug.Log(name + ": Durasi hit/stun selesai. Kembali ke Default.");
            TransitionToState(PlayerState.Default);
        }
    }

    /// <summary>
    /// Memicu state Hit ketika player terkena serangan musuh.
    /// </summary>
    public void TriggerGetHit(float duration)
    {
        // ketika player sedang state Block, semua Hit musuh diabaikan
        if (currentState == PlayerState.Blocking)
        {
            Debug.Log(name + ": Menghindari hit karena sedang BLOCK.");
            return;
        }

        // ketika player sedang Dash , semua hit musuh diabaikan
        if (currentState == PlayerState.Dashing)
        {
            Debug.Log(name + ": Menghindari hit karena sedang DASH.");
            return;
        }

        TransitionToState(PlayerState.Hit);
        hitTimer = duration;
        rb.linearVelocity = Vector2.zero;
        PlayAnimation("MCHit");
        Debug.Log(name + ": Terkena hit! Memainkan animasi MCHit selama " + duration + " detik.");
    }

    void TransitionToState(PlayerState newState)
    {
        currentState = newState;
    }

    void PlayAnimation(string stateName)
    {
        if (animator != null)
        {
            animator.Play(stateName);
        }
    }

    // --- PUBLIC METHODS YANG DIPANGGIL OLEH UNITY ANIMATION EVENTS ---

    /// <summary>
    /// Event 1: Mengaktifkan jendela kombo agar input serangan berikutnya bisa diterima.
    /// </summary>
    public void AnimationEvent_StartCombo()
    {
        if (currentState != PlayerState.Attacking) return;
        canInputCombo = true;
    }

    /// <summary>
    /// Event 2: Batas akhir kombo. Jika tombol kombo sudah ditekan, pindah ke animasi berikutnya di titik ini.
    /// </summary>
    public void AnimationEvent_EndCombo()
    {
        if (currentState != PlayerState.Attacking) return;

        if (wantsNextZ)
        {
            if (currentAttackIndex == 1)
            {
                ExecuteAttack(2);
            }
            else if (currentAttackIndex == 2)
            {
                ExecuteAttack(3);
            }
        }
    }

    /// <summary>
    /// Event 3: Mengakhiri serangan sepenuhnya jika tidak ada kombo lanjutan, lalu kembali ke status Default (Idle/Run).
    /// </summary>
    public void AnimationEvent_EndAttack()
    {
        if (currentState != PlayerState.Attacking) return;

        TransitionToState(PlayerState.Default);
        wantsNextZ = false;
        canInputCombo = false;
    }
}