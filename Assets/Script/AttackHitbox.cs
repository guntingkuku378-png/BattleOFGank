using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        Enemy enemy =
            other.GetComponentInParent<Enemy>();

        if(enemy == null) return;

        if(!enemy.canBeHit) return;

        enemy.TakeDamage();
    }
}