using UnityEngine;

public class ProgressBar : MonoBehaviour
{
    [Header("Reference")]
    public Transform fill;

    [Header("Value")]
    public float maxValue = 100f;
    public float currentValue = 0f;

    [Header("Charge")]
    public float holdDelay = 0.2f;
    public float chargeSpeed = 100f;

    private bool isHolding;
    private bool goingUp = true;
    private float holdTimer;

    void Update()
    {
        HandleInput();
        HandleCharge();
        UpdateBar();
    }

    void HandleInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            isHolding = true;
            holdTimer = 0f;

            currentValue = 0f;
            goingUp = true;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isHolding = false;

            Debug.Log("Final Value : " + currentValue);

            currentValue = 0f;
            holdTimer = 0f;
            goingUp = true;
        }
    }

    void HandleCharge()
    {
        if (!isHolding)
            return;

        holdTimer += Time.deltaTime;

        if (holdTimer < holdDelay)
            return;

        if (goingUp)
        {
            currentValue += chargeSpeed * Time.deltaTime;

            if (currentValue >= maxValue)
            {
                currentValue = maxValue;
                goingUp = false;
            }
        }
        else
        {
            currentValue -= chargeSpeed * Time.deltaTime;

            if (currentValue <= 0f)
            {
                currentValue = 0f;
                goingUp = true;
            }
        }
    }

    void UpdateBar()
    {
        float percent =
            Mathf.Clamp01(currentValue / maxValue);

        Vector3 scale = fill.localScale;
        scale.x = percent;
        fill.localScale = scale;

        Vector3 pos = fill.localPosition;
        pos.x = (percent - 1f) * 0.5f;
        fill.localPosition = pos;
    }
}