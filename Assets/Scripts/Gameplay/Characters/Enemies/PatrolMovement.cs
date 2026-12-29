using UnityEngine;
using Core.Constants;
using Core.Physics;

namespace Gameplay.Characters.Enemies
{
    public sealed class PatrolMovement : MonoBehaviour
    {
        [SerializeField] Transform leftEdge, rightEdge, enemy;
        [SerializeField] float speed = 2f, idleDuration = 1f;

        public Transform LeftEdge => leftEdge;
        public Transform RightEdge => rightEdge;

        Animator? anim;
        Rigidbody2D? enemyBody;
        SpriteFacing facing;
        bool movingLeft;
        float idleTimer;

        void Awake()
        {
            if (enemy == null) enemy = transform;
            if (leftEdge == null || rightEdge == null)
            {
                Debug.LogError($"[{name}] PatrolMovement requires both patrol edges.", this);
                enabled = false;
                return;
            }
            anim = enemy.GetComponent<Animator>();
            facing = new(enemy.localScale);
            enemyBody = KinematicBody.Prepare(enemy);
        }

        void OnDisable() => anim?.SetBool(GameConstants.Anim.Moving, false);

        void FixedUpdate()
        {
            if (enemy == null || leftEdge == null || rightEdge == null) return;
            float dir = movingLeft ? -1f : 1f;
            Transform target = movingLeft ? leftEdge : rightEdge;
            float delta = target.position.x - enemy.position.x;
            // Overlap-tolerant arrival test: comparing signs fails when the enemy sits past the edge.
            bool reached = movingLeft ? delta >= 0f : delta <= 0f;

            if (reached)
            {
                anim?.SetBool(GameConstants.Anim.Moving, false);
                if ((idleTimer += Time.fixedDeltaTime) >= idleDuration)
                {
                    movingLeft = !movingLeft;
                    idleTimer = 0;
                }
            }
            else
            {
                anim?.SetBool(GameConstants.Anim.Moving, true);
                facing.Apply(enemy, dir);
                var next = enemy.position + Vector3.right * (dir * speed * Time.fixedDeltaTime);
                KinematicBody.MoveTo(enemyBody, enemy, next);
            }
        }
    }
}
