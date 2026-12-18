using System.Collections;
using Cardstorm.Localization;
using Cardstorm.Player;
using Cardstorm.Progression;
using TMPro;
using UnityEngine;

namespace Cardstorm.UI
{
    // Pantalla de derrota: se abre poco después de morir el jugador.
    public class DefeatScreen : RunEndScreen
    {
        [Tooltip("Segundos entre la muerte y la pantalla, en tiempo real.")]
        [SerializeField, Min(0f)] float showDelay = 0.8f;

        [Tooltip("Opcional. Enemigo que dio el último golpe; oculto si no hay.")]
        [SerializeField] TMP_Text killerText;

        void OnEnable()
        {
            if (health != null) health.Died += OnDied;
        }

        void OnDisable()
        {
            if (health != null) health.Died -= OnDied;
        }

        void OnDied() => StartCoroutine(ShowAfterDelay());

        IEnumerator ShowAfterDelay()
        {
            // El reloj se para ya, para que el tiempo mostrado sea el de la muerte.
            if (clock != null) clock.Paused = true;
            var summary = SummaryFor(false);
            if (showDelay > 0f) yield return new WaitForSecondsRealtime(showDelay);
            Show(summary);
            ShowKiller(summary);
        }

        void ShowKiller(RunSummary summary)
        {
            if (killerText == null) return;
            bool known = summary.KillerId != null;
            killerText.gameObject.SetActive(known);
            if (!known) return;

            string enemy = L10n.GetContent(L10nKeys.EnemyName(summary.KillerId), summary.KillerId);
            string kind = L10n.Get(summary.KillerKind == HitKind.Projectile ? L10nKeys.EndHitProjectile : L10nKeys.EndHitContact);
            killerText.text = L10n.Format(L10nKeys.EndKiller, enemy, kind);
        }
    }
}
