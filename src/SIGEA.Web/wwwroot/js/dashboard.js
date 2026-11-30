// Gráficas del dashboard con Chart.js. Los datos llegan en un bloque JSON (no ejecutable) generado por el servidor.
(function () {
    'use strict';
    const nodo = document.getElementById('datos-dashboard');
    if (!nodo || typeof Chart === 'undefined') return;
    const d = JSON.parse(nodo.textContent);

    const paleta = ['#156082', '#B8892B', '#198754', '#6F42C1', '#0B7A9E', '#C2255C', '#C8641A', '#15253A'];
    Chart.defaults.font.family = '"Segoe UI", system-ui, sans-serif';
    Chart.defaults.color = '#66768A';
    Chart.defaults.plugins.legend.labels.usePointStyle = true;
    Chart.defaults.maintainAspectRatio = false;

    const crear = (id, cfg) => { const el = document.getElementById(id); if (el) new Chart(el, cfg); };

    crear('gCategorias', {
        type: 'doughnut',
        data: { labels: d.categorias.etiquetas, datasets: [{ data: d.categorias.valores, backgroundColor: d.categorias.colores || paleta, borderWidth: 2, borderColor: '#fff' }] },
        options: { cutout: '64%', plugins: { legend: { position: 'right' } } }
    });

    crear('gMeses', {
        type: 'line',
        data: {
            labels: d.meses.etiquetas,
            datasets: [{
                label: 'Inscripciones', data: d.meses.valores, borderColor: '#156082', borderWidth: 3, tension: .35, fill: true,
                pointBackgroundColor: '#fff', pointBorderColor: '#156082', pointRadius: 4,
                backgroundColor: (ctx) => {
                    const g = ctx.chart.ctx.createLinearGradient(0, 0, 0, ctx.chart.height);
                    g.addColorStop(0, 'rgba(21,96,130,.28)'); g.addColorStop(1, 'rgba(21,96,130,0)');
                    return g;
                }
            }]
        },
        options: { plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#EEF2F6' } }, x: { grid: { display: false } } } }
    });

    crear('gTipos', {
        type: 'polarArea',
        data: { labels: d.tipos.etiquetas, datasets: [{ data: d.tipos.valores, backgroundColor: paleta.map(c => c + 'CC') }] },
        options: { plugins: { legend: { position: 'bottom' } }, scales: { r: { ticks: { display: false }, grid: { color: '#EEF2F6' } } } }
    });

    crear('gSatisfaccion', {
        type: 'bar',
        data: { labels: d.satisfaccion.etiquetas, datasets: [{ data: d.satisfaccion.valores, backgroundColor: d.satisfaccion.colores, borderRadius: 8 }] },
        options: { indexAxis: 'y', plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#EEF2F6' } }, y: { grid: { display: false } } } }
    });

    crear('gTop', {
        type: 'bar',
        data: { labels: d.top.etiquetas, datasets: [{ label: 'Inscritos', data: d.top.valores, backgroundColor: '#156082', borderRadius: 8, maxBarThickness: 38 }] },
        options: { plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#EEF2F6' } }, x: { grid: { display: false }, ticks: { autoSkip: false, maxRotation: 30 } } } }
    });

    crear('gEdad', {
        type: 'bar',
        data: { labels: d.edad.etiquetas, datasets: [{ label: 'Participantes', data: d.edad.valores, backgroundColor: '#B8892B', borderRadius: 8, maxBarThickness: 46 }] },
        options: { plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#EEF2F6' } }, x: { grid: { display: false } } } }
    });

    crear('gSexo', {
        type: 'pie',
        data: { labels: d.sexo.etiquetas, datasets: [{ data: d.sexo.valores, backgroundColor: ['#156082', '#B8892B', '#9AA8B8'], borderWidth: 2, borderColor: '#fff' }] },
        options: { plugins: { legend: { position: 'bottom' } } }
    });
})();
