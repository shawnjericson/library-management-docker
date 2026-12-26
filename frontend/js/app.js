// Frontend gọi API bằng đường dẫn tương đối /api/...: Nginx chuyển tiếp (reverse proxy) sang container Backend,
// nên trình duyệt chỉ nói chuyện với một địa chỉ duy nhất và không cần cấu hình CORS.
const API = "/api";

const rows = document.getElementById("book-rows");
const emptyMessage = document.getElementById("empty");
const bookCount = document.getElementById("book-count");
const bookForm = document.getElementById("book-form");
const categoryForm = document.getElementById("category-form");
const categorySelect = document.getElementById("categoryId");
const keywordInput = document.getElementById("keyword");
const apiStatus = document.getElementById("api-status");
const toast = document.getElementById("toast");

const priceFormat = new Intl.NumberFormat("vi-VN");

/** Lỗi do API trả về (ProblemDetails): có thông báo chung và lỗi theo từng field. */
class ApiError extends Error {
  constructor(message, fieldErrors = {}) {
    super(message);
    this.fieldErrors = fieldErrors;
  }
}

async function request(path, options = {}) {
  let response;
  try {
    response = await fetch(API + path, {
      ...options,
      headers: { Accept: "application/json", ...(options.body ? { "Content-Type": "application/json" } : {}) },
    });
  } catch {
    setStatus(false);
    throw new ApiError("Không kết nối được tới máy chủ.");
  }

  setStatus(response.status < 500);
  if (response.status === 204) {
    return null;
  }

  const isJson = (response.headers.get("Content-Type") ?? "").includes("json");
  const body = isJson ? await response.json() : null;
  if (!response.ok) {
    throw new ApiError(body?.detail ?? body?.title ?? `Lỗi ${response.status}.`, body?.errors ?? {});
  }

  return body;
}

function setStatus(ok) {
  apiStatus.textContent = ok ? "Đã kết nối API" : "Mất kết nối API";
  apiStatus.className = `status ${ok ? "ok" : "down"}`;
}

let toastTimer;
function showToast(message, isError = false) {
  toast.textContent = message;
  toast.className = `toast${isError ? " error" : ""}`;
  toast.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { toast.hidden = true; }, 4000);
}

/** Tạo ô bảng bằng textContent: dữ liệu người dùng nhập không bao giờ được chèn như HTML. */
function cell(text, className) {
  const td = document.createElement("td");
  td.textContent = text;
  if (className) {
    td.className = className;
  }
  return td;
}

function renderBooks(books) {
  rows.replaceChildren(...books.map((book) => {
    const tr = document.createElement("tr");
    tr.dataset.id = book.id;

    const remove = document.createElement("button");
    remove.type = "button";
    remove.className = "btn btn-danger";
    remove.textContent = "Xóa";
    remove.setAttribute("aria-label", `Xóa sách ${book.title}`);
    remove.addEventListener("click", () => deleteBook(book, remove));

    const actions = document.createElement("td");
    actions.className = "actions";
    actions.append(remove);

    tr.append(
      cell(book.id, "num"),
      cell(book.title),
      cell(book.author),
      cell(book.categoryName),
      cell(priceFormat.format(book.price), "num"),
      cell(book.quantity === 0 ? "Hết hàng" : book.quantity, book.quantity === 0 ? "num out-of-stock" : "num"),
      actions,
    );
    return tr;
  }));

  emptyMessage.hidden = books.length > 0;
  bookCount.textContent = `(${books.length})`;
}

async function loadBooks() {
  const keyword = keywordInput.value.trim();
  const query = keyword ? `?keyword=${encodeURIComponent(keyword)}` : "";
  try {
    renderBooks(await request(`/books${query}`));
  } catch (error) {
    showToast(error.message, true);
  }
}

async function loadCategories(selectedId) {
  try {
    const categories = await request("/categories");
    categorySelect.replaceChildren(...categories.map((category) => {
      const option = document.createElement("option");
      option.value = category.id;
      option.textContent = category.name;
      return option;
    }));

    if (categories.length === 0) {
      const option = document.createElement("option");
      option.value = "";
      option.textContent = "Chưa có thể loại, hãy thêm ở bên dưới";
      categorySelect.append(option);
    } else if (selectedId) {
      categorySelect.value = selectedId;
    }
  } catch (error) {
    showToast(error.message, true);
  }
}

function clearErrors(form) {
  form.querySelectorAll(".field-error").forEach((p) => { p.textContent = ""; });
  form.querySelectorAll(".invalid").forEach((input) => input.classList.remove("invalid"));
}

/** Hiển thị lỗi validate của API ngay dưới field tương ứng. Trả về false nếu không có lỗi theo field. */
function showFieldErrors(form, fieldErrors) {
  let shown = false;
  for (const [field, messages] of Object.entries(fieldErrors)) {
    const target = form.querySelector(`[data-error-for="${field}" i]`);
    if (target) {
      target.textContent = messages.join(" ");
      target.closest(".field, form")?.querySelector("input, select")?.classList.add("invalid");
      shown = true;
    }
  }
  return shown;
}

bookForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  clearErrors(bookForm);

  const data = new FormData(bookForm);
  const book = {
    title: data.get("title").trim(),
    author: data.get("author").trim(),
    price: Number(data.get("price")),
    quantity: Number(data.get("quantity")),
    categoryId: Number(data.get("categoryId")),
  };

  const button = document.getElementById("add-button");
  button.disabled = true;
  try {
    const created = await request("/books", { method: "POST", body: JSON.stringify(book) });
    const categoryId = categorySelect.value;
    bookForm.reset();
    categorySelect.value = categoryId;
    showToast(`Đã thêm sách "${created.title}".`);
    await loadBooks();
    document.getElementById("title").focus();
  } catch (error) {
    if (!showFieldErrors(bookForm, error.fieldErrors ?? {})) {
      showToast(error.message, true);
    }
  } finally {
    button.disabled = false;
  }
});

async function deleteBook(book, button) {
  if (!confirm(`Xóa sách "${book.title}"?`)) {
    return;
  }

  button.disabled = true;
  try {
    await request(`/books/${book.id}`, { method: "DELETE" });
    showToast(`Đã xóa sách "${book.title}".`);
  } catch (error) {
    showToast(error.message, true);
  }
  await loadBooks();
}

categoryForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  clearErrors(categoryForm);

  const input = document.getElementById("category-name");
  try {
    const created = await request("/categories", { method: "POST", body: JSON.stringify({ name: input.value.trim() }) });
    input.value = "";
    await loadCategories(created.id);
    showToast(`Đã thêm thể loại "${created.name}".`);
  } catch (error) {
    if (!showFieldErrors(categoryForm, error.fieldErrors ?? {})) {
      showToast(error.message, true);
    }
  }
});

let searchTimer;
keywordInput.addEventListener("input", () => {
  clearTimeout(searchTimer);
  searchTimer = setTimeout(loadBooks, 300);
});

loadCategories();
loadBooks();
