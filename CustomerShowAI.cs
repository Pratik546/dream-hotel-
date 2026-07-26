using UnityEngine;

public class CustomerShowAI : MonoBehaviour
{
    public Animator animator;
    public Transform pizzaAttachPoint;
    public Vector3 pizzaLocalScale = Vector3.one;

    private GameObject carriedPizza;

    public void AttachPizza(GameObject pizzaPrefab)
    {
        ClearCarriedPizza();
        if (pizzaPrefab == null)
            return;

        GameObject pizzaVis = Instantiate(pizzaPrefab);
        AttachPizzaInstance(pizzaVis);
    }

    public void AttachPizzaInstance(GameObject pizzaInstance)
    {
        ClearCarriedPizza();
        if (pizzaInstance == null)
            return;

        Transform parent = pizzaAttachPoint != null ? pizzaAttachPoint : transform;
        pizzaInstance.transform.SetParent(parent, false);
        pizzaInstance.transform.localPosition = Vector3.zero;
        pizzaInstance.transform.localRotation = Quaternion.identity;
        if (pizzaLocalScale != Vector3.one)
            pizzaInstance.transform.localScale = pizzaLocalScale;

        carriedPizza = pizzaInstance;
    }

    public void PlaySitAndEat()
    {
        if (animator == null)
            return;

        animator.SetTrigger("Sit");
        animator.SetBool("Eating", true);
    }

    public void ClearCarriedPizza()
    {
        if (carriedPizza != null)
        {
            Destroy(carriedPizza);
            carriedPizza = null;
        }
    }
}
