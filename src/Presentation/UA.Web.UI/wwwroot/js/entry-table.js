// UAS: the large entry tables, for example marks and attendance (UI-45). Only the pages with such a table load it.

(function () {
    var fields = '.uas-entry-table tbody input:not([type="hidden"]), .uas-entry-table tbody select';

    // The field in the same column, some rows up or down; or the next one in the row. A row without the field is skipped.
    function neighbour(field, rowStep, columnStep) {
        var row = field.closest('tr');
        if (columnStep !== 0) {
            var inRow = Array.prototype.slice.call(row.querySelectorAll('input:not([type="hidden"]):not(:disabled), select:not(:disabled)'));
            return inRow[inRow.indexOf(field) + columnStep];
        }
        var column = field.closest('td').cellIndex;
        for (row = sibling(row, rowStep); row; row = sibling(row, rowStep)) {
            var cell = row.cells[column];
            var found = cell && cell.querySelector('input:not([type="hidden"]):not(:disabled), select:not(:disabled)');
            if (found) {
                return found;
            }
        }
        return null;
    }

    function sibling(row, step) {
        return step > 0 ? row.nextElementSibling : row.previousElementSibling;
    }

    // Inside a text, left and right move the cursor; at its end, or with all of it selected, they move to the next field.
    function isAtEdge(field, step) {
        if (field.type !== 'text') {
            return true;
        }
        var length = field.value.length;
        var isAllSelected = field.selectionStart === 0 && field.selectionEnd === length;
        return isAllSelected || (field.selectionStart === field.selectionEnd && field.selectionStart === (step > 0 ? length : 0));
    }

    document.addEventListener('keydown', function (event) {
        var field = event.target;
        if (!field.matches(fields) || event.altKey || event.ctrlKey || event.metaKey) {
            return;
        }
        var isList = field.tagName === 'SELECT';
        var next;
        if (event.key === 'Enter') {
            event.preventDefault(); // Enter goes down and never sends a half filled table
            if (field.dataset.uasMax) {
                check(field); // in the last row the field is not left, so it gets no change event
            }
            next = neighbour(field, event.shiftKey ? -1 : 1, 0);
        } else if (event.key === 'ArrowDown' && !isList) {
            next = neighbour(field, 1, 0);
        } else if (event.key === 'ArrowUp' && !isList) {
            next = neighbour(field, -1, 0);
        } else if (event.key === 'ArrowRight' && !event.shiftKey && isAtEdge(field, 1)) {
            next = neighbour(field, 0, 1);
        } else if (event.key === 'ArrowLeft' && !event.shiftKey && isAtEdge(field, -1)) {
            next = neighbour(field, 0, -1);
        }
        if (next) {
            event.preventDefault();
            next.focus();
            if (next.type === 'text') {
                next.select();
            }
        }
    });

    // The reason why a value is wrong, or an empty text. An empty field is allowed: nothing has been entered yet.
    function findProblem(field) {
        var text = field.value.trim();
        if (text === '') {
            return '';
        }
        var min = Number(field.dataset.uasMin);
        var max = Number(field.dataset.uasMax);
        var decimals = Number(field.dataset.uasDecimals);
        var parts = /^[0-9]+(?:\.([0-9]+))?$/.exec(text);
        var isRight = parts && (parts[1] || '').length <= decimals && Number(text) >= min && Number(text) <= max;
        return isRight ? '' : 'Enter ' + (decimals > 0 ? 'a number' : 'a whole number') + ' from ' + min + ' to ' + max
            + (decimals > 0 ? ', with at most ' + decimals + ' digits after the point.' : '.');
    }

    function check(field) {
        var problem = findProblem(field);
        field.classList.toggle('input-validation-error', problem !== '');
        field.setAttribute('aria-invalid', problem === '' ? 'false' : 'true');
        document.getElementById(field.getAttribute('aria-describedby')).textContent = problem;
        return problem === '';
    }

    document.addEventListener('change', function (event) {
        if (event.target.matches('.uas-entry-table [data-uas-max]')) {
            check(event.target);
        }
    });

    // Runs before the "Saving…" of site.js, which leaves a form alone that is not sent.
    document.addEventListener('submit', function (event) {
        var wrong = Array.prototype.filter.call(event.target.querySelectorAll('.uas-entry-table [data-uas-max]'), function (field) { return !check(field); });
        if (wrong.length > 0) {
            event.preventDefault();
            wrong[0].focus();
        }
    }, true);
})();
