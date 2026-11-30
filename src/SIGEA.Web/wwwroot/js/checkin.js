// Check-in de asistencia: lector QR con la cámara (html5-qrcode) o ingreso manual / lector USB.
(function () {
    'use strict';
    const form = document.getElementById('form-checkin');
    if (!form) return;

    const input = document.getElementById('codigo');
    const caja = document.getElementById('resultado');
    const historial = document.getElementById('historial');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
    let ocupado = false;
    let ultimo = { codigo: '', hora: 0 };

    // Sonido de confirmación generado con Web Audio (sin archivos externos).
    function pitido(ok) {
        try {
            const ctx = new (window.AudioContext || window.webkitAudioContext)();
            const o = ctx.createOscillator(); const g = ctx.createGain();
            o.type = 'sine'; o.frequency.value = ok ? 880 : 220;
            g.gain.setValueAtTime(0.15, ctx.currentTime);
            g.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + (ok ? 0.25 : 0.5));
            o.connect(g); g.connect(ctx.destination); o.start(); o.stop(ctx.currentTime + 0.5);
        } catch (_) { /* sin audio */ }
    }

    function texto(el, valor) { el.textContent = valor || ''; }

    async function registrar(codigo) {
        codigo = (codigo || '').trim();
        if (!codigo || ocupado) return;
        // Evita registrar dos veces el mismo QR mientras sigue frente a la cámara.
        if (codigo === ultimo.codigo && Date.now() - ultimo.hora < 4000) return;
        ultimo = { codigo, hora: Date.now() };
        ocupado = true;
        try {
            const datos = new FormData();
            datos.append('codigo', codigo);
            datos.append('__RequestVerificationToken', token);
            const resp = await fetch(form.action, { method: 'POST', body: datos, credentials: 'same-origin' });
            if (!resp.ok) throw new Error('HTTP ' + resp.status);
            const r = await resp.json();

            caja.className = 'resultado-checkin mb-3 ' + r.tipo;
            texto(caja.querySelector('[data-r=icono]'), r.exito ? '✔' : '!');
            texto(caja.querySelector('[data-r=mensaje]'), r.mensaje);
            texto(caja.querySelector('[data-r=participante]'), r.participante ? r.participante + ' · ' + r.cedula : '');
            texto(caja.querySelector('[data-r=evento]'), r.evento);
            pitido(r.exito);

            const li = document.createElement('li');
            li.className = 'd-flex justify-content-between';
            const izq = document.createElement('span');
            izq.innerHTML = r.exito ? '<i class="bi bi-check-circle-fill text-success me-1"></i>' : '<i class="bi bi-exclamation-triangle-fill text-warning me-1"></i>';
            izq.appendChild(document.createTextNode(r.participante || r.mensaje));
            const der = document.createElement('span');
            der.className = 'text-muted';
            der.textContent = r.hora;
            li.append(izq, der);
            historial.prepend(li);
            document.getElementById('sin-historial')?.remove();
        } catch (err) {
            caja.className = 'resultado-checkin mb-3 danger';
            texto(caja.querySelector('[data-r=mensaje]'), 'No se pudo registrar: ' + err.message);
        } finally {
            ocupado = false;
            input.value = '';
            input.focus();
        }
    }

    form.addEventListener('submit', function (e) { e.preventDefault(); registrar(input.value); });

    // Lector con cámara
    const btnCam = document.getElementById('btn-camara');
    let lector = null;
    btnCam?.addEventListener('click', async function () {
        if (typeof Html5Qrcode === 'undefined') { alert('El lector de cámara no está disponible. Use el ingreso manual.'); return; }
        if (lector) {
            await lector.stop(); lector = null;
            btnCam.innerHTML = '<i class="bi bi-camera-video"></i> Activar cámara';
            return;
        }
        lector = new Html5Qrcode('lector');
        try {
            await lector.start({ facingMode: 'environment' }, { fps: 10, qrbox: { width: 240, height: 240 } }, registrar);
            btnCam.innerHTML = '<i class="bi bi-stop-circle"></i> Detener cámara';
        } catch (err) {
            lector = null;
            alert('No se pudo acceder a la cámara: ' + err + '\nUse el ingreso manual o un lector USB.');
        }
    });

    input.focus();
})();
