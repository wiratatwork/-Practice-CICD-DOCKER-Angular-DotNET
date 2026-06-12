import { Component, inject, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService, UserProfile } from '../services/auth';
import { TodoService, TodoItem } from '../services/todo.service';
import { Observable } from 'rxjs';
import { skip, take } from 'rxjs/operators';

@Component({
    selector: 'app-welcome',
    standalone: true,
    imports: [CommonModule, FormsModule],
    templateUrl: './welcome.component.html',
    styleUrl: './welcome.component.css'
})
export class WelcomeComponent implements OnInit {
    private authService = inject(AuthService);
    private todoService = inject(TodoService);
    private router = inject(Router);
    private cdr = inject(ChangeDetectorRef);

    user$!: Observable<UserProfile | null>;
    todos: TodoItem[] = [];
    isLoading = true;
    isTodosLoading = false;
    isSavingTodo = false;
    errorMessage = '';
    successMessage = '';

    newTodoTitle = '';
    newTodoDescription = '';
    editingTodoId: string | null = null;
    editingTitle = '';
    editingDescription = '';

    ngOnInit(): void {
        // Check if authenticated before loading component
        if (!this.authService.isAuthenticated()) {
            this.router.navigate(['/login']);
            return;
        }

        this.user$ = this.authService.currentUser$;

        // Subscribe to get initial user value or wait for it to arrive
        this.authService.currentUser$.pipe(
            take(1)
        ).subscribe({
            next: (user) => {
                this.isLoading = false;
                if (!user) {
                    // No user from first emission, if we have token, wait for auth service to load it
                    if (this.authService.isAuthenticated()) {
                        // Will be loaded by AuthService.checkStoredToken()
                        // Subscribe again to wait for real user
                        this.authService.currentUser$.pipe(
                            skip(1),
                            take(1)
                        ).subscribe({
                            next: (loadedUser) => {
                                if (loadedUser) {
                                    this.loadTodos();
                                } else {
                                    this.errorMessage = 'User not found or session expired';
                                }
                            }
                        });
                    } else {
                        this.errorMessage = 'User not found or session expired';
                    }
                } else {
                    // User already loaded (e.g., after login)
                    this.loadTodos();
                }
            }
        });
    }

    loadTodos(): void {
        this.isTodosLoading = true;
        this.todoService.getTodos().subscribe({
            next: (response) => {
                this.todos = response.items || [];
                this.isTodosLoading = false;
                this.cdr.detectChanges();
            },
            error: (_err) => {
                this.errorMessage = 'Failed to load todos';
                this.isTodosLoading = false;
                this.cdr.detectChanges();
            }
        });
    }

    addTodo(): void {
        if (!this.newTodoTitle.trim()) {
            this.errorMessage = 'Title is required';
            return;
        }

        this.isSavingTodo = true;
        this.errorMessage = '';
        this.successMessage = '';

        this.todoService.createTodo(this.newTodoTitle, this.newTodoDescription).subscribe({
            next: (response) => {
                if (response.data) {
                    this.todos.unshift(response.data);
                    this.newTodoTitle = '';
                    this.newTodoDescription = '';
                    this.successMessage = 'Todo added successfully';
                } else {
                    this.errorMessage = 'Failed to add todo: no data returned';
                }
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            },
            error: (_err) => {
                this.errorMessage = 'Failed to add todo';
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            }
        });
    }

    editTodo(todo: TodoItem): void {
        this.editingTodoId = todo.id;
        this.editingTitle = todo.title;
        this.editingDescription = todo.description;
    }

    cancelEdit(): void {
        this.editingTodoId = null;
        this.editingTitle = '';
        this.editingDescription = '';
    }

    saveTodo(): void {
        if (!this.editingTodoId) return;

        if (!this.editingTitle.trim()) {
            this.errorMessage = 'Title is required';
            return;
        }

        const todo = this.todos.find(t => t.id === this.editingTodoId);
        if (!todo) return;

        this.isSavingTodo = true;
        this.errorMessage = '';
        this.successMessage = '';

        this.todoService.updateTodo(this.editingTodoId, this.editingTitle, this.editingDescription, todo.isCompleted).subscribe({
            next: (response) => {
                if (response.data) {
                    const index = this.todos.findIndex(t => t.id === this.editingTodoId);
                    if (index > -1) {
                        this.todos[index] = response.data;
                    }
                    this.cancelEdit();
                    this.successMessage = 'Todo updated successfully';
                } else {
                    this.errorMessage = 'Failed to update todo';
                }
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            },
            error: (_err) => {
                this.errorMessage = 'Failed to update todo';
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            }
        });
    }

    toggleComplete(todo: TodoItem): void {
        this.isSavingTodo = true;
        this.errorMessage = '';

        this.todoService.updateTodo(todo.id, todo.title, todo.description, !todo.isCompleted).subscribe({
            next: (response) => {
                if (response.data) {
                    const index = this.todos.findIndex(t => t.id === todo.id);
                    if (index > -1) {
                        this.todos[index] = response.data;
                    }
                }
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            },
            error: (_err) => {
                this.errorMessage = 'Failed to update todo';
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            }
        });
    }

    deleteTodo(id: string): void {
        if (!confirm('Are you sure you want to delete this todo?')) {
            return;
        }

        this.isSavingTodo = true;
        this.errorMessage = '';

        this.todoService.deleteTodo(id).subscribe({
            next: (response) => {
                this.todos = this.todos.filter(t => t.id !== id);
                this.successMessage = 'Todo deleted successfully';
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            },
            error: (_err) => {
                this.errorMessage = 'Failed to delete todo';
                this.isSavingTodo = false;
                this.cdr.detectChanges();
            }
        });
    }

    logout(): void {
        this.authService.logout();
        this.router.navigate(['/login']);
    }
}
