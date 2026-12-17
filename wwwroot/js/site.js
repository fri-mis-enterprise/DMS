// Please see documentation at https://docs.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// Please see documentation at https://docs.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

//sorting
$(document).ready(function () {
    $('#myTable').DataTable({
        "stateSave": true,
        "deferRender": true,
        "paging": true, // Enable pagination
        "lengthChange": true, // Disable length change
        "searching": true, // Enable search box
        "info": true, // Enable table information display
        "autoWidth": false, // Disable auto width calculation
        "order": [], // Disable initial sorting
        "columnDefs": [
            { "targets": 'no-sort', "orderable": false } // Disable sorting for specific columns
        ],
        "language": {
            "emptyTable": "No data available in table",
            "info": "Showing _START_ to _END_ of _TOTAL_ entries",
            "infoEmpty": "Showing 0 to 0 of 0 entries",
            "infoFiltered": "(filtered from _MAX_ total entries)",
            "zeroRecords": "No matching records found",
            "lengthMenu": "Show _MENU_ entries",
            "search": "Search:",
            "paginate": {
                "first": "First",
                "last": "Last",
                "next": "Next",
                "previous": "Previous"
            }
        }
    });
});


//sorting remove sorting
$(document).ready(function () {
    $('#myTableNoSort').DataTable({
        "ordering": false,
        "stateSave": true
    });
});

//dropwdown
$(document).ready(function () {
    $('.js-select2').select2({
        placeholder: "Select an option...",
        allowClear: true,
        width: 'resolve',
        theme: 'classic'
    });
});

$(document).ready(function () {
    $('.js-multiple').select2({
        placeholder: "Select an option",
        allowClear: true,
        width: 'resolve',
        closeOnSelect: false
    });
});