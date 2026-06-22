using UnityEngine;

public class EnemyBody : MonoBehaviour
{
    private Enemy enemyParent;

    void Start()
    {
        // Mendapatkan referensi Enemy parent script dari objek induk
        enemyParent = GetComponentInParent<Enemy>();
        if (enemyParent == null)
        {
            Debug.LogWarning(name + ": Enemy parent component tidak ditemukan!");
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (enemyParent == null) return;

        // Poin 4: Ketika down, enemy tidak bisa di-hit sampai dia bangun kembali
        if (enemyParent.currentState == Enemy.EnemyState.Down) return;

        // Hanya mendeteksi damage jika Y-align musuh dan player sejajar (kedalaman 2.5D)
        if (!enemyParent.canBeHit) return;

        // Cari PlayerMovement dari objek tabrakan (karena Arms & Head berada di dalam GameObject Player)
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player == null) return;

        // Pastikan player sedang dalam state Attacking untuk memicu hit
        if (player.currentState != PlayerMovement.PlayerState.Attacking) return;

        // Menggunakan ToLower() dan Contains() agar pencarian nama lebih toleran (misal: "Arms", "arms", "Arms Collider")
        string colliderName = other.gameObject.name.ToLower();

        if (colliderName.Contains("arms"))
        {
            // Down state jika player berhasil melancarkan Perfect Combo (Z, Z, Z, X)
            if (player.currentAttackIndex == 4 && player.isPerfectComboFinisher)
            {
                Debug.Log("Musuh terkena combo ZZZX, musuh down state");
                enemyParent.TriggerDownState();
            }
            else
            {
                // Jika mengenai pukulan biasa (termasuk Z, ZZ, atau ZZZ)
                Debug.Log("musuh terkena hit -2");
                enemyParent.TriggerGetHit();
            }
        }
        else if (colliderName.Contains("head"))
        {
            // Down state jika player berhasil melancarkan Perfect Combo (Z, Z, Z, X) menggunakan Head
            if (player.currentAttackIndex == 4 && player.isPerfectComboFinisher)
            {
                Debug.Log("Musuh terkena combo ZZZX (Head), musuh down state");
                enemyParent.TriggerDownState();
            }
            else
            {
                // Jika mengenai Head biasa
                Debug.Log("musuh terkena hit -5");
                enemyParent.TriggerGetHit();
            }
        }
    }
}
