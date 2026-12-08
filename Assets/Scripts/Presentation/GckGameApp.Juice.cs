using UnityEngine;

namespace MemoryShop.Presentation
{
    /// <summary>Reward juice shared by Candy pages: coins that fly into the wallet chip.</summary>
    public sealed partial class GckGameApp
    {
        // Set by the hub top bar and CoinChip: where the wallet's coin disc sits (design pixels, top-left origin).
        RectTransform walletRt;
        Vector2 walletAt = new Vector2(1440, 64);

        /// <summary>A little stream of coins arcs from <paramref name="from"/> into the wallet, which bounces as each lands.</summary>
        void FlyCoins(Vector2 from, int amount)
        {
            if (page == null || Tw.Instant || amount <= 0) return;
            var target = walletAt; var wallet = walletRt;
            int count = Mathf.Clamp(amount / 10, 3, 9);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var coin = GckArt.Image(page, "Candy/items/coin", from.x - 22, from.y - 22, 44, 44, true); coin.name = "Flying coin";
                var rt = coin.rectTransform;
                var a = rt.anchoredPosition; var b = new Vector2(target.x, -target.y);
                var lift = new Vector2(Random.Range(-90f, 90f), Random.Range(120f, 220f));
                rt.localScale = Vector3.zero;
                Tw.Run(rt, Tw.ChMove, .62f, Ease.InOutSine, k =>
                {
                    // Quadratic arc: up and out first, then down into the wallet.
                    var mid = (a + b) / 2 + lift;
                    rt.anchoredPosition = Vector2.LerpUnclamped(Vector2.LerpUnclamped(a, mid, k), Vector2.LerpUnclamped(mid, b, k), k);
                    float s = k < .15f ? k / .15f : 1 - (k - .7f) / .3f * .5f;
                    rt.localScale = Vector3.one * Mathf.Clamp(s, .5f, 1.1f);
                    rt.localRotation = Quaternion.Euler(0, 0, k * 360);
                }, () =>
                {
                    if (rt != null) Destroy(rt.gameObject);
                    feel.Sound("coin", 1 + index * .06f, .45f, true);
                    if (wallet != null) Tw.Punch(wallet, .12f, .25f);
                }, index * .07f);
            }
        }
    }
}
