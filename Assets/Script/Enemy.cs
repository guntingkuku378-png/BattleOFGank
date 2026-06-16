using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Combat")]
    public bool canBeHit;

    [Header("Y Detection")]
    public float attackableRange = 0.5f;

    private Transform player;
    

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        if(playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    void Update()
    {
        if(player == null) return;

        float yGap =
            Mathf.Abs(
                player.position.y -
                transform.position.y
            );

        canBeHit = yGap < attackableRange;
    }

    public void TakeDamage()
    {
        Debug.Log(name + " terkena damage!");
    }
}