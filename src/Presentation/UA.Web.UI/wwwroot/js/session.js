// UI-64: two minutes before the session ends, a small window asks "Stay signed in?".
(function () {
    var dialog = document.getElementById('uas-session-warning');
    if (!dialog || !window.bootstrap) {
        return;
    }
    var seconds = parseInt(dialog.getAttribute('data-session-seconds'), 10);
    var warnBefore = 120;
    var keepAliveUrl = dialog.getAttribute('data-keep-alive-url');
    var signInUrl = dialog.getAttribute('data-sign-in-url');
    var modal = window.bootstrap.Modal.getOrCreateInstance(dialog, { backdrop: 'static', keyboard: false });
    var warnTimer;
    var endTimer;

    function toSignIn() {
        window.location.href = signInUrl + '?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
    }

    function schedule() {
        window.clearTimeout(warnTimer);
        window.clearTimeout(endTimer);
        warnTimer = window.setTimeout(function () { modal.show(); }, Math.max(0, seconds - warnBefore) * 1000);
        endTimer = window.setTimeout(toSignIn, seconds * 1000);
    }

    dialog.querySelector('[data-uas-stay]').addEventListener('click', function () {
        window.fetch(keepAliveUrl, { credentials: 'same-origin', cache: 'no-store' }).then(function (response) {
            if (response.ok && !response.redirected) {
                modal.hide();
                schedule();
            } else {
                toSignIn();
            }
        }, toSignIn);
    });

    if (seconds > 0) {
        schedule();
    }
}());
