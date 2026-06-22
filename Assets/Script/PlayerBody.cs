using UnityEngine;

public class PlayerBody : MonoBehaviour
{
    private PlayerMovement playerParent;

    [Tooltip("Durasi stun/fase terkena pukul (Get Hit) milik player.")]
    public float hitStunDuration = 0.5f;

    void Start()
    {
        playerParent = GetComponentInParent<PlayerMovement>();
        if (playerParent == null)
        {
            Debug.LogWarning(name + ": Player parent component (PlayerMovement) tidak ditemukan!");
        }
        else
        {
            Debug.Log(name + ": PlayerBody berhasil terhubung ke " + playerParent.name);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (playerParent == null) return;

        Debug.Log("PlayerBody: Menerima Trigger dari GameObject: " + other.gameObject.name + " (Layer: " + LayerMask.LayerToName(other.gameObject.layer) + ")");

        // ketika player sedang state Block/Dash, semua Hit musuh diabaikan
        if (playerParent.currentState == PlayerMovement.PlayerState.Blocking ||
            playerParent.currentState == PlayerMovement.PlayerState.Dashing)
        {
            Debug.Log("PlayerBody: Hit diabaikan karena player sedang dalam state: " + playerParent.currentState);
            return;
        }

        // Cari Enemy parent script dari objek tabrakan (karena Arm2 & Kepala berada di dalam GameObject Enemy)
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy == null)
        {
            Debug.Log("PlayerBody: Collider " + other.gameObject.name + " tidak memiliki component Enemy di parent-nya.");
            return;
        }

        Debug.Log("PlayerBody: Menabrak musuh " + enemy.name + " (State Musuh: " + enemy.currentState + ")");

        // Pastikan enemy sedang dalam state menyerang (Attacking atau SpecialDash)
        if (enemy.currentState != Enemy.EnemyState.Attacking && enemy.currentState != Enemy.EnemyState.SpecialDash)
        {
            Debug.Log("PlayerBody: Hit diabaikan karena state musuh bukan Attacking/SpecialDash (State saat ini: " + enemy.currentState + ")");
            return;
        }

        // Jika dalam state SpecialDash, cek apakah srudukan sudah pernah mengenai player
        if (enemy.currentState == Enemy.EnemyState.SpecialDash && enemy.hasSrudukHit)
        {
            Debug.Log("PlayerBody: Hit diabaikan karena srudukan sudah pernah mengenai player.");
            return;
        }

        // Hanya mendeteksi hit jika posisi Y player dan musuh sejajar (kedalaman 2.5D)
        float yGap = Mathf.Abs(playerParent.transform.position.y - enemy.transform.position.y);
        Debug.Log("PlayerBody: Cek Posisi Y -> Player Y: " + playerParent.transform.position.y + ", Enemy Y: " + enemy.transform.position.y + ", Selisih Y: " + yGap + ", Batas Toleransi: " + enemy.attackableRange);
        if (yGap > enemy.attackableRange)
        {
            Debug.Log("PlayerBody: Hit diabaikan karena Y gap melebihi batas toleransi (" + yGap + " > " + enemy.attackableRange + ")");
            return;
        }

        // Menggunakan ToLower() agar pencarian nama lebih fleksibel
        string colliderName = other.gameObject.name.ToLower();
        Debug.Log("PlayerBody: Memeriksa nama collider: " + colliderName);

        // Pencarian nama yang fleksibel agar bisa mendeteksi "Arm2", "Arm 2", "Kepala", "Head"
        if (colliderName.Contains("arm2") || colliderName.Contains("arm 2"))
        {
            Debug.Log("You Get Hit -2");
            playerParent.TriggerGetHit(hitStunDuration);
            if (enemy.currentState == Enemy.EnemyState.SpecialDash)
            {
                enemy.hasSrudukHit = true;
            }
        }
        else if (colliderName.Contains("kepala") || colliderName.Contains("head"))
        {
            Debug.Log("You Get Hit-5");
            playerParent.TriggerGetHit(hitStunDuration);
            if (enemy.currentState == Enemy.EnemyState.SpecialDash)
            {
                enemy.hasSrudukHit = true;
            }
        }
        else
        {
            Debug.Log("PlayerBody: Nama collider tidak cocok dengan 'arm2' / 'arm 2' maupun 'kepala' / 'head' (Nama: " + colliderName + ")");
        }
    }
}
