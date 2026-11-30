// Global helper functions for UniDecoder (loaded as a classic script from App.razor; uses Bootstrap 5 toast CSS, no JS libraries)

function cp(cp, name) {
    let ch = String.fromCodePoint(cp);
    //console.log("About to copy " + ch + " - " + name);
    navigator.clipboard.writeText(ch)
        .then( function() { showToast(`'${name}' is copied`); },
               function() { window.prompt("Use Ctrl+C to copy the character '" + name + "'", ch); }
            );
}

let toastTimer;

function showToast(message) {
    document.getElementById('toastMessage').textContent = message;
    const toast = document.querySelector('.toast');
    toast.classList.add('show'); // Bootstrap CSS: .fade animates the opacity

    // auto hide after 1 second; restart the timer when a new toast is shown before that
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.classList.remove('show'), 1000);
}
