using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BulletHell
{
    [RequireComponent(typeof(Health))]
    public class PlayerMovement : MonoBehaviour
    {
        public GameObject[] guns;
        public float speed;
        private Vector2 input;
        private Vector2 mousePos;
        private Animator animator;
        private Rigidbody2D rigidbody;
        private int gunNum;
        private Health health;

        void Start()
        {
            animator = GetComponent<Animator>(); //获取动画
            rigidbody = GetComponent<Rigidbody2D>(); //获取刚体
            health = GetComponent<Health>(); //获取健康组件
            if (health == null)
                health = gameObject.AddComponent<Health>();

            health.Damaged += OnPlayerDamaged;
            health.Died += OnPlayerDie;

            guns[0].SetActive(true); //默认启用第一把武器
        }

        void Update()
        {
            if (health.isDead)
            {
                rigidbody.linearVelocity = Vector2.zero;
                animator.SetBool("isMoving", false);
                return;
            }

            SwitchGun();
            input.x = Input.GetAxisRaw("Horizontal");// A/D 或 ←/→ ：返回 -1, 0, 1
            input.y = Input.GetAxisRaw("Vertical");// W/S 或 ↑/↓ ：返回 -1, 0, 1

            rigidbody.linearVelocity = input.normalized * speed;
            mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);

            if (mousePos.x > transform.position.x)
            {
                transform.rotation = Quaternion.Euler(new Vector3(0, 0, 0)); //朝右
            }
            else
            {
                transform.rotation = Quaternion.Euler(new Vector3(0, 180, 0)); //朝左
            }

            if (input != Vector2.zero)
                animator.SetBool("isMoving", true);// 有输入，播放跑步动画
            else
                animator.SetBool("isMoving", false);// 无输入，播放待机动画
        }

        void OnDestroy()
        {
            if (health == null)
                return;

            health.Damaged -= OnPlayerDamaged;
            health.Died -= OnPlayerDie;
        }

        void SwitchGun()
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                guns[gunNum].SetActive(false);
                if (--gunNum < 0)
                {
                    gunNum = guns.Length - 1;
                }
                guns[gunNum].SetActive(true);
            }
            if (Input.GetKeyDown(KeyCode.E))
            {
                guns[gunNum].SetActive(false);
                if (++gunNum > guns.Length - 1)
                {
                    gunNum = 0;
                }
                guns[gunNum].SetActive(true);
            }
        }

        void OnPlayerDamaged(int currentHealth, int maxHealth)
        {
            Debug.Log($"Player HP: {currentHealth}/{maxHealth}");
        }

        void OnPlayerDie()
        {
            Debug.Log("Game Over");
            rigidbody.linearVelocity = Vector2.zero;
            animator.SetBool("isMoving", false);

            foreach (GameObject gun in guns)
            {
                gun.SetActive(false);
            }

            enabled = false;
        }
    }
}
