async function postFormData(url, data) {
    const token = document.querySelector('meta[name="csrf-token"]')?.content
        || document.querySelector('input[name="__RequestVerificationToken"]')?.value;

    const response = await fetch(url, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'X-CSRF-TOKEN': token
        },
        body: JSON.stringify(data)
    });

    return response;
}
