using System;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class DeliveryHandler : MonoBehaviour
    {
        public struct DeliveryResult
        {
            public CustomerController Customer;
            public IceCreamRecipe Recipe;
            public int PlayerId;
            public bool IsCorrect;
        }

        public event Action<DeliveryResult> DeliveryResolved;

        public bool TryResolve(
            CustomerController customer,
            IceCreamRecipe recipe,
            int playerId)
        {
            if (customer == null ||
                customer.CurrentState !=
                    CustomerController.State.OrderAssigned)
            {
                return false;
            }

            bool isCorrect =
                recipe != null &&
                customer.CurrentOrder.IsValid &&
                recipe.Matches(
                    customer.CurrentOrder.Recipe.BaseIngredient,
                    customer.CurrentOrder.Recipe.Topping);

            if (isCorrect)
            {
                customer.CompleteOrder();
            }
            else
            {
                customer.FailOrder();
            }

            DeliveryResolved?.Invoke(new DeliveryResult
            {
                Customer = customer,
                Recipe = recipe,
                PlayerId = playerId,
                IsCorrect = isCorrect
            });
            return true;
        }
    }
}
