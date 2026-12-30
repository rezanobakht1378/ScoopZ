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
            return TryResolve(
                customer,
                recipe,
                playerId,
                out _);
        }

        public bool TryResolve(
            CustomerController customer,
            IceCreamRecipe recipe,
            int playerId,
            out DeliveryResult result)
        {
            result = default;
            if (customer == null ||
                !CanReceiveDelivery(customer))
            {
                Debug.Log(
                    $"Customer hit ignored because customer state is {(customer == null ? "missing" : customer.CurrentState.ToString())}.",
                    customer);
                return false;
            }

            bool isResponse =
                customer.IsResponding;
            if (isResponse &&
                !customer.CanRespond(playerId))
            {
                return false;
            }

            bool isCorrect =
                recipe != null &&
                customer.CurrentOrder.IsValid &&
                recipe.Matches(
                    customer.CurrentOrder.Recipe.BaseIngredient,
                    customer.CurrentOrder.Recipe.Topping);
            if (!isCorrect)
            {
                string ordered = customer.CurrentOrder.IsValid
                    ? customer.CurrentOrder.DisplayName
                    : "none";
                string delivered = recipe == null
                    ? "none"
                    : recipe.DisplayName;
                Debug.Log(
                    $"Customer {customer.CustomerId} ordered {ordered} but received {delivered}.",
                    customer);
            }

            if (isCorrect)
            {
                customer.CompleteOrder();
                ScoreManager.AddScore(playerId, 1);
                MatchStats.RecordCorrectDelivery(playerId);
                if (AudioController.Instance != null)
                {
                    AudioController.Instance.PlayGoodFeedback();
                }
            }
            else
            {
                // Wrong recipes use this reject path now.
                // Disgusted ice cream will reuse the same reject path later.
                customer.RejectDelivery(playerId, false);
                ScoreManager.AddScore(playerId, -1);
                MatchStats.RecordWrongDelivery(playerId);
                if (AudioController.Instance != null)
                {
                    AudioController.Instance.PlayBadFeedback();
                }
            }

            result = new DeliveryResult
            {
                Customer = customer,
                Recipe = recipe,
                PlayerId = playerId,
                IsCorrect = isCorrect
            };
            DeliveryResolved?.Invoke(result);
            return true;
        }

        private static bool CanReceiveDelivery(
            CustomerController customer)
        {
            if (customer.IsResponding)
            {
                return true;
            }

            if (!customer.CurrentOrder.IsValid)
            {
                return false;
            }

            return customer.CurrentState ==
                       CustomerController.State.OrderAssigned ||
                   customer.CurrentState ==
                       CustomerController.State.WaitingForOrder ||
                   customer.CurrentState ==
                       CustomerController.State.EnteringArena;
        }
    }
}
