// wwwroot/site.js
function showAlert(message) {
    alert(message);
}

window.sendMessageToBlazor = (component) =>
    component.invokeMethodAsync('UpdateMessage', 'Hello from JavaScript!');

window.scrollToTop = () => window.scrollTo({ top: 0, behavior: 'smooth' });
