using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Conta pura do marcador de objetivo: onde ele fica na tela (testável).</summary>
    public static class WaypointMath
    {
        /// <summary>
        /// Recebe o ponto em coordenadas de viewport (0..1; z positivo = na frente da câmera).
        /// Devolve verdadeiro se ele está visível; senão, <paramref name="x"/> e <paramref name="y"/>
        /// saem presos à borda da tela, na direção em que o jogador precisa virar.
        /// </summary>
        public static bool ToScreenEdge(float vx, float vy, float vz, float margin, out float x, out float y)
        {
            bool behind = vz <= 0f;
            if (behind)
            {
                // A projeção de um ponto atrás da câmera vem espelhada.
                vx = 1f - vx;
                vy = 1f - vy;
            }

            if (!behind && vx >= margin && vx <= 1f - margin && vy >= margin && vy <= 1f - margin)
            {
                x = vx;
                y = vy;
                return true;
            }

            float dx = vx - 0.5f;
            float dy = vy - 0.5f;
            float reach = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
            if (reach < 1e-4f)
            {
                // Exatamente atrás: aponta para baixo, o jogador dá meia-volta.
                dx = 0f;
                dy = -1f;
                reach = 1f;
            }
            float scale = (0.5f - margin) / reach;
            x = 0.5f + dx * scale;
            y = 0.5f + dy * scale;
            return false;
        }
    }
}
