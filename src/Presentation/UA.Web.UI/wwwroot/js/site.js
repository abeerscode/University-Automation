// UAS: the little JavaScript of every page (UI-68).

// UI-50: a button that sends a form is switched off and says "Saving…", so the form is never sent twice.
// It runs after the form's own checks (a form with errors is not sent) and after the browser has collected the
// form data, so the name and value of the clicked button are still sent.
document.addEventListener('submit', function (event) {
    var form = event.target;
    if (event.defaultPrevented || (form.getAttribute('method') || 'get').toLowerCase() !== 'post') {
        return;
    }
    if (window.jQuery && window.jQuery(form).data('validator') && !window.jQuery(form).valid()) {
        return;
    }
    window.setTimeout(function () {
        var buttons = form.querySelectorAll('button[type="submit"], button:not([type])');
        buttons.forEach(function (button) {
            button.setAttribute('data-uas-text', button.textContent);
            button.disabled = true;
            if (button.classList.contains('btn') && !button.classList.contains('btn-link')) {
                button.textContent = 'Saving…';
            }
        });
        // A download (FR-SEC-12) stays on the page, so nothing would switch the buttons on again: do it after a while.
        if (form.hasAttribute('data-uas-download')) {
            window.setTimeout(function () { buttons.forEach(switchOn); }, downloadLockMilliseconds);
        }
    }, 0);
});

var downloadLockMilliseconds = 5000;

function switchOn(button) {
    if (!button.hasAttribute('data-uas-text')) {
        return;
    }
    button.disabled = false;
    button.textContent = button.getAttribute('data-uas-text');
    button.removeAttribute('data-uas-text');
}

// After Back, some browsers show the page from their cache with the buttons still switched off: switch them on again.
window.addEventListener('pageshow', function (event) {
    if (!event.persisted) {
        return;
    }
    document.querySelectorAll('button[data-uas-text]').forEach(switchOn);
});
