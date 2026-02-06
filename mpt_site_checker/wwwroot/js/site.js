document.addEventListener("DOMContentLoaded", () => {
    const input = document.getElementById("urlInput");
    const testBox = document.querySelector(".sc-testbox");
    const resultBox = document.querySelector(".sc-result");

    document.querySelectorAll(".sc-test-pill").forEach(pill => {
        pill.addEventListener("click", () => {
            input.value = pill.textContent.trim();
            input.focus();
        });
    });

    if (testBox && resultBox) {
        resultBox.insertAdjacentElement("afterend", testBox);
    }
});
