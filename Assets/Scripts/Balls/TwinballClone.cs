using UnityEngine;
using System.Collections;

public class TwinballClone : Ball
{
    [SerializeField]
    private float thinkInterval = 0.5f;

    [SerializeField]
    private float launchPower = 10f;
    private TwinBall parent;
    private int familyID;
    private Transform attackTarget;
    private bool initialized;

    private void Start()
    {
        InvokeRepeating(nameof(UpdateMovement),0f,thinkInterval);
    }

    public void Initialize(TwinBall owner,int inheritedFamilyID,float lifetime)
    {
        parent = owner;
        familyID = inheritedFamilyID;
        initialized = true;

        StartCoroutine(DestroyAfterTime(lifetime));
    }

    public void SetAttackTarget(Transform target)
    {
        attackTarget = target;
    }
    //the cloneball knows where it isd by knowing where it isnt
    private void UpdateMovement()
    {
        if (!initialized)
            return;

        Vector3 direction =
            CalculateAttackDirection();

        if (direction.sqrMagnitude > 0.01f)
        {
            currentDirection =
                direction.normalized;

            Launch(
                currentDirection,
                launchPower);
        }
    }

    private Vector3 CalculateAttackDirection()
    {
        if (attackTarget != null)
        {
            return
                (attackTarget.position
                - transform.position)
                .normalized;
        }

        if (parent != null)
        {
            Transform enemy =
                parent.GetClosestEnemy();

            if (enemy != null)
            {
                attackTarget = enemy;

                return
                    (enemy.position
                    - transform.position)
                    .normalized;
            }
        }

        return currentDirection;
    }

    private IEnumerator DestroyAfterTime(
        float lifetime)
    {
        yield return new WaitForSeconds(
            lifetime);

        if (parent != null)
        {
            parent.NotifyCloneDestroyed();
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (parent != null)
        {
            parent.NotifyCloneDestroyed();
        }
    }

    //should not use ability
    public override void Ability()
    {
        throw new System.NotImplementedException();
    }
}