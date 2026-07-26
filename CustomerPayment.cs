using UnityEngine;

namespace DreamHotel.MoneyStackSystem
{
    /// <summary>
    /// Component attached to the Customer prefab that triggers payment animations and spawns money.
    /// </summary>
    public class CustomerPayment : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The animator component on the customer.")]
        [SerializeField] private Animator animator;

        [Tooltip("The hand/origin transform where money is spawned for payment.")]
        [SerializeField] private Transform payOrigin;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (payOrigin == null)
            {
                // Fallback to customer pizza carry point if available
                CustomerAI customerAI = GetComponent<CustomerAI>();
                if (customerAI != null && customerAI.pizzaCarryPoint != null)
                {
                    payOrigin = customerAI.pizzaCarryPoint;
                }
                else
                {
                    payOrigin = transform;
                }
            }
        }

        /// <summary>
        /// Initiates payment by playing payment triggers and flying cash to the target MoneyStack.
        /// </summary>
        public void Pay(MoneyStack targetStack, int amount)
        {
            if (targetStack == null) return;

            // 1. Play payment/celebrate animation
            if (animator != null)
            {
                animator.SetTrigger("Celebrate");
            }

            // 2. Spawn money bundle and fly it to the stack
            Vector3 spawnPos = payOrigin != null ? payOrigin.position : transform.position + Vector3.up * 1.2f;
            targetStack.AddMoneyWithFly(amount, spawnPos);
        }
    }
}
