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
                (customer.CurrentState !=
                    CustomerController.State.OrderAssigned &&
                 !customer.IsResponding))
            {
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

            if (isCorrect)
            {
                customer.CompleteOrder();
                ScoreManager.AddScore(
                    playerId,
                    isResponse ? 2 : 1);
            }
            else
            {
                customer.FailOrder();
                ScoreManager.AddScore(playerId, -1);
                if (!isResponse)
                {
                    ApplyWrongDeliveryPenalty(
                        customer,
                        playerId);
                }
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

        private void ApplyWrongDeliveryPenalty(
            CustomerController customer,
            int shootingPlayerId)
        {
            PlayerController shootingPlayer =
                GetPlayer(shootingPlayerId);
            if (shootingPlayer != null)
            {
                shootingPlayer.ApplyStun(2f);
            }

            PlayerController otherPlayer =
                GetPlayer(shootingPlayerId == 1 ? 2 : 1);
            if (otherPlayer == null)
            {
                return;
            }

            customer.ResponseTimedOut -=
                HandleResponseTimeout;
            customer.ResponseTimedOut +=
                HandleResponseTimeout;
            customer.BeginResponse(
                otherPlayer.transform,
                otherPlayer.PlayerId,
                15f);
        }

        private void HandleResponseTimeout(
            CustomerController customer,
            int targetPlayerId)
        {
            ScoreManager.AddScore(targetPlayerId, -1);
        }

        private static PlayerController GetPlayer(int playerId)
        {
            GameObject player =
                GameObject.Find($"Player {playerId}");
            return player == null
                ? null
                : player.GetComponent<PlayerController>();
        }
    }
}
