// =====================================================================
//  SIGEA · Comportamiento común de la interfaz.
//  Sin JavaScript en línea: la Content-Security-Policy solo permite scripts propios.
// =====================================================================
(function () {
    'use strict';

    // Confirmación antes de acciones sensibles: <form data-confirmar="¿Seguro?">
    document.addEventListener('submit', function (e) {
        const form = e.target;
        const msg = form.getAttribute('data-confirmar');
        if (msg && !window.confirm(msg)) e.preventDefault();
    });

    // Envío automático de filtros al cambiar un <select data-autoenviar>
    document.querySelectorAll('[data-autoenviar]').forEach(function (el) {
        el.addEventListener('change', function () { el.form && el.form.submit(); });
    });

    // Vista previa de imágenes antes de subirlas: <input type=file data-preview="#idContenedor">
    document.querySelectorAll('input[type=file][data-preview]').forEach(function (input) {
        input.addEventListener('change', function () {
            const destino = document.querySelector(input.getAttribute('data-preview'));
            if (!destino) return;
            destino.innerHTML = '';
            Array.from(input.files || []).slice(0, 10).forEach(function (f) {
                if (!f.type.startsWith('image/')) return;
                const col = document.createElement('div');
                col.className = 'col-6 col-md-3';
                const img = document.createElement('img');
                img.className = 'img-fluid rounded border';
                img.alt = f.name;
                img.src = URL.createObjectURL(f);
                col.appendChild(img);
                destino.appendChild(col);
            });
        });
    });

    // Galería del evento: clic en miniatura cambia la imagen principal.
    document.querySelectorAll('[data-galeria]').forEach(function (thumb) {
        thumb.addEventListener('click', function () {
            const principal = document.querySelector(thumb.getAttribute('data-galeria'));
            if (!principal) return;
            principal.src = thumb.getAttribute('data-grande');
            document.querySelectorAll('[data-galeria]').forEach(t => t.classList.remove('active'));
            thumb.classList.add('active');
        });
    });

    // Mostrar/ocultar campos según la modalidad del evento.
    const modalidad = document.querySelector('[data-modalidad]');
    if (modalidad) {
        const actualizar = function () {
            const v = modalidad.value; // 1 Presencial, 2 Virtual, 3 Híbrido
            document.querySelectorAll('[data-si-presencial]').forEach(el => el.classList.toggle('d-none', v === '2'));
            document.querySelectorAll('[data-si-virtual]').forEach(el => el.classList.toggle('d-none', v === '1'));
        };
        modalidad.addEventListener('change', actualizar);
        actualizar();
    }

    // Menú lateral en móviles.
    const toggler = document.querySelector('[data-toggle-sidebar]');
    if (toggler) toggler.addEventListener('click', () => document.querySelector('.sidebar').classList.toggle('abierta'));

    // Las alertas se ocultan solas a los 7 segundos.
    document.querySelectorAll('.alertas .alert').forEach(function (a) {
        setTimeout(function () { a.classList.remove('show'); setTimeout(() => a.remove(), 300); }, 7000);
    });

    // Copiar al portapapeles: <button data-copiar="texto">
    document.querySelectorAll('[data-copiar]').forEach(function (b) {
        b.addEventListener('click', function () {
            navigator.clipboard.writeText(b.getAttribute('data-copiar')).then(function () {
                const original = b.innerHTML;
                b.innerHTML = '<i class="bi bi-check2"></i> Copiado';
                setTimeout(() => b.innerHTML = original, 1500);
            });
        });
    });

    // Imprimir página
    document.querySelectorAll('[data-imprimir]').forEach(b => b.addEventListener('click', () => window.print()));

    // Formulario "Cancelar evento": muestra el campo motivo cuando se elige ese estado.
    document.querySelectorAll('[data-requiere-motivo]').forEach(function (btn) {
        btn.addEventListener('click', function (e) {
            const motivo = window.prompt('Indique el motivo de la cancelación del evento:');
            if (!motivo) { e.preventDefault(); return; }
            btn.form.querySelector('input[name=motivo]').value = motivo;
        });
    });
})();
