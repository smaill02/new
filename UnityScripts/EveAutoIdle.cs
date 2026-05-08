// EveAutoIdle.cs — small "alive" loop so she micro-reacts even when no
// command arrives. Tiny head sways, occasional gaze shifts.

using UnityEngine;

public class EveAutoIdle : MonoBehaviour
{
    public EveDriver driver;
    public float gazeChangeEvery = 4f;

    private float t;
    private Vector2 gazeTarget;

    void Awake() { if (driver == null) driver = GetComponent<EveDriver>(); }

    void Update()
    {
        t += Time.deltaTime;
        if (t >= gazeChangeEvery)
        {
            t = 0f;
            gazeTarget = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.2f));
        }
        if (driver != null)
        {
            float bx = Mathf.Sin(Time.time * 0.7f) * 0.05f;
            driver.LookAt(gazeTarget.x + bx, gazeTarget.y);
        }
    }
}
