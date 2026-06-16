using UnityEngine;

public class BasketballController : MonoBehaviour
{
    public enum BallState
    {
        Idle,
        Dribble,
        Pull,
        Thrown,
        Rolling
    }

    // public enum EnemyState
    // {
    //     ThrowBall
    // }

    [Header("State")]
    public BallState currentState = BallState.Idle;

    [Header("Pickup")]
    public float pickupRange = 1f;
    public bool canPickup = true;

    public Transform player;
    public Transform arm1;

    [Header("Dribble")]
    public float bounceHeight = 0.4f;
    public float bounceSpeed = 8f;

    [Header("Offset")]
    public Vector3 dribbleOffset =
        new Vector3(0.6f, 0f, 0f);

    [Header("Shoot")]
    public ProgressBar powerBar;

    public float maxShootForce = 5f;
    public float distanceMultiplier = 3f;

    [Header("Arc")]
    public float arcHeight = 1.5f;
    public float travelTime = 0.4f;

    private float bounceTimer;

    private Vector3 startPos;
    private Vector3 targetPos;
    private float travelTimer;
    [Header("Rolling")]
public float rollingSpeed = 8f;
public float rollingDrag = 10f;

private Vector3 rollingDirection;
private float currentRollingSpeed;

    void Start()
    {
        GameObject playerObj =
            GameObject.Find("Player");

        GameObject armObj =
            GameObject.Find("Arm1");

        if(playerObj != null)
            player = playerObj.transform;

        if(armObj != null)
            arm1 = armObj.transform;
    }

    void Update()
    {
        switch(currentState)
        {
            case BallState.Idle:
                UpdateIdle();
                break;

            case BallState.Dribble:
                UpdateDribble();
                break;

            case BallState.Pull:
                UpdatePull();
                break;

            case BallState.Thrown:
                UpdateThrown();
                break;

            case BallState.Rolling:
                UpdateRolling();
                break;
        }
        
    }

    
    

    void UpdateIdle()
    {
        if(!canPickup)
            return;

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        if(distance <= pickupRange)
        {
            EnterDribbleState();
        }
    }

    void UpdateDribble()
    {
        bounceTimer += Time.deltaTime;

        float bounce =
            Mathf.Abs(
                Mathf.Sin(
                    bounceTimer * bounceSpeed
                )
            );

        Vector3 target =
            arm1.position +
            dribbleOffset;

        target.y -=
            bounce * bounceHeight;

        transform.position = target;

        if(Input.GetMouseButtonDown(0))
        {
            currentState =
                BallState.Pull;
        }
    }

    void UpdatePull()
    {
        transform.position =
            arm1.position +
            dribbleOffset;

        if(Input.GetMouseButtonUp(0))
        {
            ShootBall();
        }
    }

    void ShootBall()
    {
        float force =
            (powerBar.currentValue /
            powerBar.maxValue)
            * maxShootForce;

        Vector3 mouseWorld =
            Camera.main
            .ScreenToWorldPoint(
                Input.mousePosition
            );

        mouseWorld.z = 0;

        Vector3 dir =
            (
                mouseWorld -
                transform.position
            ).normalized;

        startPos =
            transform.position;

        targetPos =
            startPos +
            dir *
            force *
            distanceMultiplier;

        travelTimer = 0f;

        canPickup = false;
        rollingDirection = dir;
currentRollingSpeed = force * 2f;

        Invoke(
            nameof(EnablePickup),
            0.2f
        );

        currentState =
            BallState.Thrown;

        Debug.Log(
            "Shoot Force : "
            + force
        );
    }

    void UpdateThrown()
    {
        travelTimer += Time.deltaTime;

        float t =
            travelTimer /
            travelTime;

        t = Mathf.Clamp01(t);

        Vector3 pos =
            Vector3.Lerp(
                startPos,
                targetPos,
                t
            );

        float arc =
            Mathf.Sin(
                t * Mathf.PI
            ) * arcHeight;

        pos.y += arc;

        transform.position = pos;

        if(t >= 1f)
        {
            currentState =
                BallState.Rolling;
        }
    }

    void EnablePickup()
    {
        canPickup = true;
    }

    void UpdateRolling()
{
    transform.position +=
        rollingDirection *
        currentRollingSpeed *
        Time.deltaTime;

    currentRollingSpeed -=
        rollingDrag *
        Time.deltaTime;

    currentRollingSpeed =
        Mathf.Max(
            currentRollingSpeed,
            0f
        );

    if(currentRollingSpeed <= 0.1f)
    {
        currentState =
            BallState.Idle;
    }
}

    void EnterDribbleState()
    {
        currentState =
            BallState.Dribble;

        bounceTimer = 0f;

        Debug.Log(
            "Ball Picked Up"
        );
    }
    private void OnTriggerEnter2D(Collider2D other)
{
    Enemy enemy =
        other.GetComponentInParent<Enemy>();

    if(enemy == null)
        return;

    BallBounce(enemy);
}

void BallBounce(Enemy enemy)
{
    Vector2 dir =
        (
            transform.position -
            enemy.transform.position
        ).normalized;

    rollingDirection = dir;

    currentRollingSpeed = 6f;

    currentState =
        BallState.Rolling;

    enemy.TakeDamage();
}
}