window.renderChart = function (productName) {
    const ctx = document.getElementById('priceChart');
    const data = {
        labels: ['Jan', 'Feb', 'Mar', 'Apr'],
        datasets: [{
            label: productName + ' Price ($)',
            data: [900, 950, 980, 999],
            borderColor: '#00b4ff',
            fill: false
        }]
    };
    new Chart(ctx, { type: 'line', data });
};
