import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';

export interface TodoItem {
    id: string;
    title: string;
    description: string;
    isCompleted: boolean;
    createdAt: string;
    updatedAt: string;
}

export interface TodoItemResponse {
    success: boolean;
    message: string;
    data?: TodoItem;
    items?: TodoItem[];
}

@Injectable({
    providedIn: 'root'
})
export class TodoService {
    private http = inject(HttpClient);
    private apiUrl = 'https://localhost:7245/api/todos';

    getTodos(): Observable<TodoItemResponse> {
        return this.http.get<TodoItemResponse>(this.apiUrl).pipe(
            catchError(this.handleError)
        );
    }

    getTodoById(id: string): Observable<TodoItemResponse> {
        return this.http.get<TodoItemResponse>(`${this.apiUrl}/${id}`).pipe(
            catchError(this.handleError)
        );
    }

    createTodo(title: string, description: string): Observable<TodoItemResponse> {
        return this.http.post<TodoItemResponse>(this.apiUrl, { title, description }).pipe(
            catchError(this.handleError)
        );
    }

    updateTodo(id: string, title: string, description: string, isCompleted: boolean): Observable<TodoItemResponse> {
        return this.http.put<TodoItemResponse>(`${this.apiUrl}/${id}`, {
            title,
            description,
            isCompleted
        }).pipe(
            catchError(this.handleError)
        );
    }

    deleteTodo(id: string): Observable<TodoItemResponse> {
        return this.http.delete<TodoItemResponse>(`${this.apiUrl}/${id}`).pipe(
            catchError(this.handleError)
        );
    }

    private handleError(error: HttpErrorResponse) {
        let errorMessage = 'An error occurred';
        if (error.error instanceof ErrorEvent) {
            errorMessage = error.error.message;
        } else {
            errorMessage = error.error?.message || `Error Code: ${error.status}`;
        }
        return throwError(() => new Error(errorMessage));
    }
}
