// wwwroot/js/validation-adapters.js
$.validator.addMethod('futuredate', function (value, element) {
    if (!value) return true;
    var date = new Date(value);
    var now = new Date();
    return date > now;
});

$.validator.unobtrusive.adapters.addBool('futuredate');
