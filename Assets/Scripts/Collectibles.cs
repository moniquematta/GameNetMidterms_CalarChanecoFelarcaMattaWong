using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[RequireComponent(typeof(PhotonView), typeof(Collider2D))]
public class Collectibles : MonoBehaviourPun
{
    public const string CountPropertyKey = "collectibles";

    private static readonly Dictionary<int, int> masterCounts = new Dictionary<int, int>();
    private static Room countsRoom;
    private bool collected;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected)
            return;

        PhotonView playerView = other.GetComponentInParent<PhotonView>();
        if (playerView == null || !playerView.CompareTag("Player") || !playerView.IsMine)
            return;

        photonView.RPC(nameof(RPC_RequestCollection), RpcTarget.MasterClient, playerView.OwnerActorNr);
    }

    [PunRPC]
    private void RPC_RequestCollection(int actorNumber, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || collected)
            return;

        if (!PhotonNetwork.OfflineMode &&
            (info.Sender == null || info.Sender.ActorNumber != actorNumber))
            return;

        Player collector = PhotonNetwork.CurrentRoom?.GetPlayer(actorNumber);
        if (collector == null)
            return;

        if (countsRoom != PhotonNetwork.CurrentRoom)
        {
            masterCounts.Clear();
            countsRoom = PhotonNetwork.CurrentRoom;
        }

        int currentCount = masterCounts.TryGetValue(actorNumber, out int knownCount)
            ? knownCount
            : GetCollectedCount(actorNumber);
        int newCount = currentCount + 1;
        if (!collector.SetCustomProperties(new Hashtable
        {
            { CountPropertyKey, newCount }
        }))
            return;

        masterCounts[actorNumber] = newCount;
        collected = true;
        photonView.RPC(nameof(RPC_ConfirmCollection), RpcTarget.AllBuffered);
    }

    [PunRPC]
    private void RPC_ConfirmCollection()
    {
        collected = true;

        foreach (Collider2D collider in GetComponentsInChildren<Collider2D>(true))
            collider.enabled = false;

        foreach (Renderer itemRenderer in GetComponentsInChildren<Renderer>(true))
            itemRenderer.enabled = false;
    }

    public static int GetCollectedCount(int actorNumber)
    {
        if (PhotonNetwork.IsMasterClient &&
            countsRoom == PhotonNetwork.CurrentRoom &&
            masterCounts.TryGetValue(actorNumber, out int masterCount))
            return masterCount;

        Player player = PhotonNetwork.CurrentRoom?.GetPlayer(actorNumber);
        if (player == null ||
            !player.CustomProperties.TryGetValue(CountPropertyKey, out object count) ||
            !(count is int))
            return 0;

        return (int)count;
    }

    public static string GetRoundSummary()
    {
        int player1Count = GetCollectedCount(1);
        int player2Count = GetCollectedCount(2);
        string winner = player1Count == player2Count
            ? "It's a tie!"
            : player1Count > player2Count ? "Player 1 wins!" : "Player 2 wins!";

        return $"{winner} Player 1: {player1Count} collectibles. Player 2: {player2Count} collectibles.";
    }
}
