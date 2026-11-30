// Global helper functions for UniDecoder (loaded as a classic script from App.razor; needs jQuery + Bootstrap)

function cp(cp, name) {
    let ch = String.fromCodePoint(cp);
    //console.log("About to copy " + ch + " - " + name);
    navigator.clipboard.writeText(ch)
        .then( function() { showToast(`'${name}' is copied`); },
               function() { window.prompt("Use Ctrl+C to copy the character '" + name + "'", ch); }
            );
}

function showToast(message) {
    $('#toastMessage').text(message);
    $('.toast').toast({autohide: true, delay:1000});
    $('.toast').toast('show'); // auto hide
}
