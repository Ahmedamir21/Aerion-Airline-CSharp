// Seat picking on the booking page: tracks the chosen seats, the total and the hidden form field.
(function () {
    // Cache the seat limit, page elements and discount settings.
    var MAX_SEATS = 9;
    var plane = document.getElementById('plane');
    // Stop when the seat map is not present on this page.
    if (!plane) return;

    var list = document.getElementById('sel-list');
    var totalEl = document.getElementById('sel-total');
    var seatsField = document.getElementById('seats-field');
    var confirmButton = document.getElementById('confirm');
    var milesSelect = document.getElementById('miles-units');
    var perUnit = window.aerionDiscountPerUnit || 0;
    var staffPercent = window.aerionStaffDiscount || 0;
    var bookingFor = document.getElementById('booking-for');
    var counterBox = document.getElementById('counter-box');
    var selfBox = document.getElementById('self-box');
    // Track currently picked seats by seat id.
    var picked = {};

    // Format a value as a dollar amount with two decimals.
    function money(value) {
        return '$' + value.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    // Counter sales for another passenger get no discount; everything else adds miles and staff percent.
    function isCounterSale() {
        return bookingFor ? bookingFor.value === 'other' : false;
    }

    // Apply the miles and staff discounts unless this is a counter sale.
    function discountedTotal(sum) {
        if (isCounterSale()) return sum;
        var units = milesSelect ? parseInt(milesSelect.value || '0', 10) : 0;
        return sum * (1 - (units * perUnit + staffPercent) / 100);
    }

    // Show the counter or self-service box for the chosen booking type.
    function applyMode() {
        // Stop when the booking-for selector is missing.
        if (!bookingFor) return;
        // Determine counter sale mode and toggle the two boxes.
        var counter = isCounterSale();
        counterBox.hidden = !counter;
        selfBox.hidden = counter;
        render();
    }

    // Redraw the selected seat list, total price and hidden seats field.
    function render() {
        var seats = Object.keys(picked);
        var sum = 0;
        // Show an empty-state note when no seats are selected.
        list.innerHTML = seats.length ? '' : '<li class="muted">No seats selected yet</li>';
        // Add each chosen seat to the list and accumulate the base sum.
        seats.forEach(function (seat) {
            sum += picked[seat].price;
            var item = document.createElement('li');
            item.textContent = seat + ' · ' + picked[seat].cabin + ' · ' + money(picked[seat].price);
            list.appendChild(item);
        });
        // Write the discounted total, hidden input and confirm button state.
        totalEl.textContent = money(discountedTotal(sum));
        seatsField.value = seats.join(',');
        confirmButton.disabled = seats.length === 0;
    }

    // Add or remove a seat while respecting the maximum seat limit.
    function toggle(seatButton) {
        var seat = seatButton.dataset.seat;
        // Deselect an already picked seat.
        if (picked[seat]) {
            delete picked[seat];
            seatButton.classList.remove('sel');
        // Select a new seat only while below the limit.
        } else if (Object.keys(picked).length < MAX_SEATS) {
            picked[seat] = { price: parseFloat(seatButton.dataset.price), cabin: seatButton.dataset.class };
            seatButton.classList.add('sel');
        }
        // Refresh the summary after every change.
        render();
    }

    // Delegate clicks on the plane to available seat buttons.
    plane.addEventListener('click', function (e) {
        // Ignore clicks that do not land on a free seat.
        var seatButton = e.target.closest('.seat.free');
        if (seatButton) toggle(seatButton);
    });

    // Recalculate totals when the miles selector changes.
    if (milesSelect) milesSelect.addEventListener('change', render);
    // Switch boxes and totals when the booking type changes.
    if (bookingFor) bookingFor.addEventListener('change', applyMode);

    // Scroll the matching cabin into view when a fare card is clicked.
    document.querySelectorAll('.fare-card').forEach(function (card) {
        card.addEventListener('click', function () {
            // Find the cabin targeted by the fare card.
            var cabin = plane.querySelector('[data-cabin="' + card.dataset.focus + '"]');
            // Scroll smoothly to the cabin when it exists.
            if (cabin) cabin.scrollIntoView({ behavior: 'smooth', block: 'center' });
        });
    });
})();
