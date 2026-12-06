using UnityEngine;

// jonah code hi (built off of rins code thank you credits to rin)

public class SpeedBall : Ball
{
    [SerializeField] private float abilityPower;

    // launch directions 
    public int rayCount = 24;

    // how far sensors can look
    public float scanDist = 25f; 

    // decision variables
    public float riskTolerance = 0.99f; 
    public float collisionPrediction = 1f;
    public float threatTimer;
    public float threatCheckCooldown = 0.1f; 

    // Update is called once per frame
    void Update()
    {
        currentDirection = GetCurrentDirection();

        if (points >= maxPoints)
        {
            points = maxPoints;
            canAbility = true;
        }

        threatTimer += Time.deltaTime;

        // dont want threats to be called each frame probably maybe
        if (canLaunch && threatTimer >= threatCheckCooldown)
        {
            threatTimer = 0f;
            CheckIncoming(); 
        }

        // launch based on timer yayyy
        if (canLaunch)
        {
            ChooseBestDirection();
            Launch(launchDirection, power);
        }
    }

    void CheckIncoming()
    {
        GameObject[] balls = GameObject.FindGameObjectsWithTag("Ball");

        foreach (GameObject ball in balls)
        { 
            // we dont care about ourselves so skip #yes
            if (ball ==  gameObject)
            {
                continue; // skip rest and move on 
            }

            Rigidbody enemyRb = ball.GetComponent<Rigidbody>();

            if (enemyRb == null)
            {
                continue; // skip rest and move on 
            }

            float distance = Vector3.Distance(transform.position, ball.transform.position);

            Vector3 directionToSelf = (transform.position - ball.transform.position).normalized;

            // is ball coming towards us?? 1 = directly ggulpp, 0 = yes but sidewways i think, -1 = no!!!!!!!! i thinl
            float alignment = Vector3.Dot(enemyRb.linearVelocity.normalized, directionToSelf);

            if (alignment > 0.8f)
            {
                float speed = enemyRb.linearVelocity.magnitude; 

                if (speed <= 0) {
                    continue; // skip rest and move on 
                }

                float timeToImpact = distance / speed; 

                if (timeToImpact < collisionPrediction) {
                    if (canAbility)
                    {
                        Ability();
                    }
                    return; 
                } 
            }
        }
    }

    void ChooseBestDirection()
    {
        float bestUtility = float.MinValue;

        // specified rayCount (24 rn to start) and 15 degree angles ..
        // though i maybe shouldve made the angles a varibale now uuhh oh well 
        for (int i = 0; i < rayCount; i++)
        {
            float angle = i * 15f;
            Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;

            float reward = 0f;
            float risk = 0f;

            RaycastHit[] hits = Physics.RaycastAll(transform.position, direction, scanDist);

            foreach (RaycastHit hit in hits){

                // point objects worthless to this guy he dont care about money at all 
                if (hit.collider.CompareTag("Point"))
                {
                    reward += 5f / Mathf.Max(hit.distance, 1f);
                }
                
                // balls = #needthat
                if (hit.collider.CompareTag("Ball") && hit.collider.gameObject != gameObject)
                {
                    reward += 25f / Mathf.Max(hit.distance, 1f);
                }
            }
            
            float utility = reward - (risk * (1f - riskTolerance));
            
            if (utility > bestUtility)
            {
                bestUtility = utility;
                launchDirection = direction;
            }

            power = maxPower;
        }
    }

    public override void Ability()
    {
        if (canAbility)
        {
            ChooseBestDirection();
            Launch(launchDirection, abilityPower, false);

            points = 0;
            canAbility = false;
        }
    }
}